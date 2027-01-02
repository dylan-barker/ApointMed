using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Serilog.Core;
using Serilog.Events;

namespace AppointMed.Api.Common.Logging;

/// <summary>
/// Masks properties that hold patient or credential data before Serilog serialises them.
/// </summary>
public sealed class RedactingDestructuringPolicy : IDestructuringPolicy
{
    public const string Mask = "[REDACTED]";

    private static readonly HashSet<string> SensitivePropertyNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "password",
        "email",
        "emailAddress",
        "phone",
        "phoneNumber",
        "mobileNumber",
        "idNumber",
        "identityNumber",
        "dateOfBirth",
        "birthDate",
        "address",
        "homeAddress",
        "postalAddress",
        "medicalAidNumber",
        "medicalNotes",
        "notes",
        "firstName",
        "lastName",
        "fullName",
    };

    public bool TryDestructure(
        object value,
        ILogEventPropertyValueFactory propertyValueFactory,
        [NotNullWhen(true)] out LogEventPropertyValue? result)
    {
        var type = value.GetType();
        if (type.IsPrimitive || type.IsEnum || value is string or decimal or DateTime or DateTimeOffset or Guid or TimeSpan)
        {
            result = null;
            return false;
        }

        var properties = type
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => property.CanRead && property.GetIndexParameters().Length == 0)
            .ToArray();

        if (properties.Length == 0 || !properties.Any(IsSensitive))
        {
            result = null;
            return false;
        }

        var logProperties = new List<LogEventProperty>(properties.Length);
        foreach (var property in properties)
        {
            if (IsSensitive(property))
            {
                logProperties.Add(new LogEventProperty(property.Name, new ScalarValue(Mask)));
                continue;
            }

            var propertyValue = property.GetValue(value);
            logProperties.Add(new LogEventProperty(
                property.Name,
                propertyValueFactory.CreatePropertyValue(propertyValue, destructureObjects: true)));
        }

        result = new StructureValue(logProperties, type.Name);
        return true;
    }

    private static bool IsSensitive(PropertyInfo property) =>
        property.IsDefined(typeof(PiiAttribute), inherit: true) ||
        SensitivePropertyNames.Contains(property.Name);
}
