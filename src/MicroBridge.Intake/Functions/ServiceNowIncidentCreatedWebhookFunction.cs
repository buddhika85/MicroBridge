using System.Text.Json;
using MicroBridge.Contracts;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using static MicroBridge.Intake.IntakeResult;

namespace MicroBridge.Intake.Functions;

public sealed class ServiceNowIncidentCreatedWebhookFunction(IntakeService intake)
{
    [Function(nameof(ServiceNowIncidentCreatedWebhookFunction))]
    public async Task<IActionResult> Run(
        [HttpTrigger(AuthorizationLevel.Function, "post", Route = "webhooks/servicenow/incident-created")] HttpRequest req,
        CancellationToken ct)
    {
        IncidentCreatedPayload? payload;
        try
        {
            payload = await req.ReadFromJsonAsync<IncidentCreatedPayload>(IntegrationEventFactory.JsonOptions, ct);
        }
        catch (JsonException)
        {
            return new BadRequestObjectResult(new { errors = new[] { "Body is not valid JSON." } });
        }

        if (payload is null)
            return new BadRequestObjectResult(new { errors = new[] { "Body is required." } });

        // Validate and Try Publishing to SB topic
        var result = await intake.HandleIncidentCreatedAsync(payload, ct);

        return result switch
        {
            Accepted a => new ObjectResult(new { messageId = a.MessageId }) { StatusCode = StatusCodes.Status202Accepted },
            ValidationFailed v => new BadRequestObjectResult(new { errors = v.Errors }),
            _ => throw new InvalidOperationException($"Unexpected result: {result.GetType().Name}")
        };
    }
}