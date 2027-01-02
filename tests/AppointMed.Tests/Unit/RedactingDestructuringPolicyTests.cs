using AppointMed.Api.Common.Logging;
using Serilog.Core;
using Serilog.Events;
using Xunit;

namespace AppointMed.Tests.Unit;

public class RedactingDestructuringPolicyTests
{
    [Fact]
    public void TryDestructure_MasksSensitiveProperties()
    {
        var policy = new RedactingDestructuringPolicy();
        var patient = new PatientLogModel
        {
            FullName = "Thandi Mokoena",
            Email = "thandi@example.com",
            SecretCode = "secret-value",
            Reference = "REF-123",
        };

        var handled = policy.TryDestructure(patient, new FakePropertyValueFactory(), out var result);

        Assert.True(handled);
        var structure = Assert.IsType<StructureValue>(result);
        var properties = structure.Properties.ToDictionary(property => property.Name, property => property.Value);
        Assert.Equal(RedactingDestructuringPolicy.Mask, Assert.IsType<ScalarValue>(properties["FullName"]).Value);
        Assert.Equal(RedactingDestructuringPolicy.Mask, Assert.IsType<ScalarValue>(properties["Email"]).Value);
        Assert.Equal(RedactingDestructuringPolicy.Mask, Assert.IsType<ScalarValue>(properties["SecretCode"]).Value);
        Assert.Equal("REF-123", Assert.IsType<ScalarValue>(properties["Reference"]).Value);
    }

    [Fact]
    public void TryDestructure_LeavesNonSensitiveObjectToDefaultDestructuring()
    {
        var policy = new RedactingDestructuringPolicy();

        var handled = policy.TryDestructure(
            new NonSensitiveModel("value"),
            new FakePropertyValueFactory(),
            out var result);

        Assert.False(handled);
        Assert.Null(result);
    }

    private sealed class PatientLogModel
    {
        public string FullName { get; init; } = string.Empty;

        public string Email { get; init; } = string.Empty;

        [Pii]
        public string SecretCode { get; init; } = string.Empty;

        public string Reference { get; init; } = string.Empty;
    }

    private sealed record NonSensitiveModel(string Value);

    private sealed class FakePropertyValueFactory : ILogEventPropertyValueFactory
    {
        public LogEventPropertyValue CreatePropertyValue(object? value, bool destructureObjects = false) =>
            new ScalarValue(value);
    }
}
