namespace MicroBridge.Intake;

public abstract record IntakeResult
{
    public sealed record Accepted(Guid MessageId) : IntakeResult;
    public sealed record ValidationFailed(IReadOnlyList<string> Errors) : IntakeResult;
}
