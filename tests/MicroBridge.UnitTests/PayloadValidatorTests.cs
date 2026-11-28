using FluentAssertions;
using MicroBridge.Contracts;
using MicroBridge.Intake.Validation;
using Xunit;

namespace MicroBridge.UnitTests;

public sealed class PayloadValidatorTests
{
    [Fact]
    public void CustomerUpdatedValidator_ValidPayload_ReturnsSuccess()
    {
        var payload = new CustomerUpdatedPayload("C1", "Alice", "+61400000000", "alice@example.com");

        var result = CustomerUpdatedPayloadValidator.Validate(payload);

        result.IsValid.Should().BeTrue();
        result.Errors.Should().BeEmpty();
    }

    [Fact]
    public void CustomerUpdatedValidator_MissingCustomerIdAndBadEmail_ReturnsTwoErrors()
    {
        var payload = new CustomerUpdatedPayload("", "Alice", null, "not-an-email");

        var result = CustomerUpdatedPayloadValidator.Validate(payload);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().HaveCount(2);
    }

    [Fact]
    public void IncidentCreatedValidator_EmptyShortDescription_ReturnsFailure()
    {
        var payload = new IncidentCreatedPayload("INC001", "", "High", "C1");

        var result = IncidentCreatedPayloadValidator.Validate(payload);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().NotBeEmpty();
    }
}
