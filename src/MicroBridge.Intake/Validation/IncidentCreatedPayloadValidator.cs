using MicroBridge.Contracts;

namespace MicroBridge.Intake.Validation;

public static class IncidentCreatedPayloadValidator
{
    // IncidentId, ShortDescription, Priority and CustomerId all required.
    public static ValidationResult Validate(IncidentCreatedPayload payload)
    {
        var errorList = new List<string>();
        if (string.IsNullOrWhiteSpace(payload.IncidentId))
        {
            errorList.Add("IncidentId is required.");
        }
        if (string.IsNullOrWhiteSpace(payload.CustomerId))
        {
            errorList.Add("Customer ID required.");
        }
        if (string.IsNullOrWhiteSpace(payload.ShortDescription))
        {
            errorList.Add("ShortDescription is required.");
        }

        if (string.IsNullOrWhiteSpace(payload.Priority))
        {
            errorList.Add("Priority is required.");
        }

        return new ValidationResult(errorList.Count == 0, errorList);
    }
}
