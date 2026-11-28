using MicroBridge.Contracts;
using System.Net.Mail;

namespace MicroBridge.Intake.Validation;

public static class CustomerUpdatedPayloadValidator
{
    // CustomerId and FullName required. Email is optional, but must be a valid address if present.
    public static ValidationResult Validate(CustomerUpdatedPayload payload)
    {
        var errorList = new List<string>();
        if (string.IsNullOrWhiteSpace(payload.CustomerId))
        {
            errorList.Add("Customer ID is required.");
        }
        if (string.IsNullOrWhiteSpace(payload.FullName))
        {
            errorList.Add("Fullname is required.");
        }

        if (!string.IsNullOrWhiteSpace(payload.Email) && !IsValidEmail(payload.Email))
        {
            errorList.Add("Email is not a valid address.");
        }

        return new ValidationResult(errorList.Count == 0, errorList);    
    }


    private static bool IsValidEmail(string email)
    {
        var trimmed = email.Trim();

        if (!MailAddress.TryCreate(trimmed, out var parsed))
            return false;

        // Reject display-name formats like "Alice <alice@example.com>"
        if (!string.Equals(parsed.Address, trimmed, StringComparison.OrdinalIgnoreCase))
            return false;

        // Require a domain with at least one dot after '@' and no trailing dot
        int atIndex = parsed.Address.IndexOf('@');
        return atIndex > 0
            && parsed.Address.IndexOf('.', atIndex) > atIndex + 1
            && !parsed.Address.EndsWith('.');
    }
}
