# MicroBridge

A small Azure project that shows how systems talk to each other through messages.

Two fake systems send events (a customer was updated, an incident was created). MicroBridge receives them, puts them on a Service Bus topic, and processes them with Azure Functions, a Logic App and Cosmos DB.

I built it to practise the things real integration work needs: message contracts, retry, dead-lettering, managed identity and monitoring.

## How it works

```mermaid
flowchart LR
    D365[Fake D365<br/>customer updated] -->|HTTP webhook| Intake
    SN[Fake ServiceNow<br/>incident created] -->|HTTP webhook| Intake
    Intake[Intake Function App<br/>check and publish] --> Topic[(Service Bus topic<br/>integration-events)]
    Topic -->|customer events| Consumer[Consumer Function App]
    Consumer -->|save latest state| Cosmos[(Cosmos DB)]
    Consumer -.->|bad message| DLQ[(Dead-letter queue)]
    Topic -->|incident events| LA[Logic App]
    LA -->|priority 1 only| Http[HTTP call out]
    Intake -.-> AI[Application Insights]
    Consumer -.-> AI
    AI --> Dash[Dashboard]
```

In simple words:

1. A webhook call arrives at **Intake**. It checks the data. Bad data gets a 400 and stops there.
2. Good data becomes an event and goes onto the **Service Bus topic**.
3. The topic has subscriptions. Each one only gets the events it asks for, using the `eventType` property.
4. The **consumer** takes customer events and saves them to **Cosmos DB**.
5. The **Logic App** takes incident events. If the priority is 1, it makes an HTTP call.
6. Everything logs to **Application Insights**, and a dashboard shows what is happening.

## The parts

| Part | What it does |
|---|---|
| Intake Function App | Two webhook endpoints. Checks the payload, publishes the event, returns 202. |
| Service Bus topic | Holds the events. Subscriptions filter by `eventType`. Duplicate detection on `MessageId`. |
| Consumer Function App | Saves customers to Cosmos DB. Ignores old or repeated events. |
| Logic App | Reads incident events and calls out for priority 1. |
| Cosmos DB | Stores one document per customer. Partition key is `customerId`. |
| Application Insights | Logs, traces and the dashboard. |

## Things I decided, and why

- **Managed identity, no connection strings.** No secrets to leak or rotate. Locally the code uses the Azure CLI login.
- **Route on a property, not the body.** Subscriptions filter on `eventType`, so nobody has to read the message body just to route it.
- **Latest state wins.** Each event has an `occurredAtUtc` time. If the stored customer is newer or the same, the event is skipped. Replaying a message does no harm.
- **Bad messages go to the dead-letter queue straight away.** Retrying bad JSON will never fix it. A service failure is different: the message is abandoned and Service Bus retries it (up to 5 times).
- **WebSockets over port 443.** Some networks block the normal Service Bus port.

## Retries

There are two kinds of failure, and they are handled differently.

- **Bad message** (broken JSON, missing fields). Retrying will never fix it, so the consumer dead-letters it straight away.
- **Temporary failure** (for example Cosmos DB cannot write for a moment). The consumer abandons the message. Service Bus puts it back and delivers it again. After the max delivery count (5 on my subscriptions, the Service Bus default is 10) it moves to the dead-letter queue.

Because a message can be delivered more than once, the consumer is idempotent (see "Latest state wins" above).

Not shown in the demo:

- The retry path is configured but I only demoed bad messages going straight to the dead-letter queue.
- I did not use Polly. Polly would retry inside the code first, in milliseconds with a short backoff, so a quick Cosmos throttle or network blip does not need a full Service Bus redelivery. Service Bus redelivery would stay as the safety net for longer failures. This is a good next improvement.

## Dashboard

![MicroBridge dashboard](Docs/images/dashboard.png)

Three charts, each one is a KQL query. KQL reads a lot like SQL: `where` filters, `summarize ... by` is group by, and `|` passes the result to the next step. You can open any tile and see its query.

A few words you will see:

- `bin(timestamp, 1h)` rounds a time down to the start of its hour. So 5:12 and 5:48 both become 5:00. That lets us count per hour.
- `severityLevel`: 0 verbose, 1 information, 2 warning, 3 error, 4 critical.
- Result code `0` means a Service Bus triggered run. It has no HTTP status.

### 1. Requests per hour by outcome

Shows how much work ran each hour, and how it ended (accepted, rejected, or a Service Bus run).

```kusto
// Chart 1: function requests per hour, grouped by outcome (last 24 hours)
requests
// Only look at the last 24 hours
| where timestamp > ago(24h)
// Turn the raw result code into a readable label
| extend Outcome = case(
    resultCode == "202", "202 Accepted",
    resultCode == "400", "400 Rejected",
    resultCode == "0", "0 Service Bus run",
    strcat(resultCode, " Other"))
// Count requests per hour per outcome
| summarize Requests = count() by Hour = bin(timestamp, 1h), Outcome
| render columnchart
```

### 2. Requests and average duration per function

Shows how busy Intake and the consumer are, and how long each one takes.

```kusto
// Chart 2: how busy each function is and how long it takes
requests
// Only the last 24 hours
| where timestamp > ago(24h)
// Count requests and average the duration (milliseconds) per function and trigger name
| summarize Requests = count(), AvgDurationMs = round(avg(duration), 0) by Function = cloud_RoleName, Trigger = name
| render barchart
```

### 3. Warnings and errors per hour, by function

Shows problems over time. Dead-lettered messages show up here.

```kusto
// Chart 3: warnings and errors per hour, by function
traces
// Last 24 hours, severity 2 and above (warning, error, critical)
| where timestamp > ago(24h) and severityLevel >= 2
// Count entries per function per hour
| summarize Entries = count() by Function = cloud_RoleName, Hour = bin(timestamp, 1h)
| render columnchart
```

## Try the dead-letter flow

1. Upload `fake-sources/dead-letter/invalid-payload.json` or `invalid-json.txt` using Service Bus Explorer.
2. The consumer rejects it and moves it to the dead-letter queue.
3. Peek the dead-letter queue on `customers-to-cosmos` and read the reason.
4. To replay: copy the message, fix it, send it again. This is manual for now.

## Run it locally

```
func start    # in src/MicroBridge.Intake (port 7071)
func start    # in src/MicroBridge.CustomerConsumer (port 7072)
```

You need `az login` and a `local.settings.json` in each Function project (git-ignored). Use the requests in `fake-sources/fake-sources.http` to test.

## What it does not do (yet)

- If two events for the same customer arrive at the same moment, one can overwrite the other. Fine for a demo. A real system would use an ETag.
- Replay from the dead-letter queue is manual.
- The Logic App makes an HTTP call, not an email. The Gmail connector cannot be used in the same Logic App as Service Bus.
- Not built: Durable Functions, Redis, API Management, real D365 or ServiceNow connections.
