namespace AppointMed.Api.Domain.Enums;

public enum CancellationReason
{
    PatientRequest,
    DoctorRequest,
    AdministratorRequest,
    Expired,
    Other,
}
