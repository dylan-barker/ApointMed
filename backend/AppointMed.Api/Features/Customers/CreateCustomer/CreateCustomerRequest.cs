namespace AppointMed.Api.Features.Customers.CreateCustomer;

public sealed class CreateCustomerRequest
{
    public string Email { get; init; } = string.Empty;

    public string FirstName { get; init; } = string.Empty;

    public string LastName { get; init; } = string.Empty;

    public string? PhoneNumber { get; init; }
}
