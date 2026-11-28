using System.Text.Json;
using MicroBridge.Contracts;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using static MicroBridge.Intake.IntakeResult;

namespace MicroBridge.Intake.Functions;

public sealed class D365CustomerUpdatedWebhookFunction(IntakeService intake)
{
    [Function(nameof(D365CustomerUpdatedWebhookFunction))]
    public async Task<IActionResult> Run(
        [HttpTrigger(AuthorizationLevel.Function, "post", Route = "webhooks/d365/customer-updated")] HttpRequest req,
        CancellationToken ct)
    {
        CustomerUpdatedPayload? payload;
        try
        {
            payload = await req.ReadFromJsonAsync<CustomerUpdatedPayload>(IntegrationEventFactory.JsonOptions, ct);
        }
        catch (JsonException)
        {
            return new BadRequestObjectResult(new { errors = new[] { "Body is not valid JSON." } });
        }

        if (payload is null)
            return new BadRequestObjectResult(new { errors = new[] { "Body is required." } });

        // Validate and Try Publishing to SB topic
        var result = await intake.HandleCustomerUpdatedAsync(payload, ct);

        return result switch
        {
            Accepted a => new ObjectResult(new { messageId = a.MessageId }) { StatusCode = StatusCodes.Status202Accepted },
            ValidationFailed v => new BadRequestObjectResult(new { errors = v.Errors }),
            _ => throw new InvalidOperationException($"Unexpected result: {result.GetType().Name}")
        };
    }
}