namespace MicroBridge.Intake.Validation;

public sealed record ValidationResult(bool IsValid, IReadOnlyList<string> Errors);
