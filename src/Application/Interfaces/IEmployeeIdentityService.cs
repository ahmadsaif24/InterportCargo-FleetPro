using InterportCargo.BusinessLogic.Entities;

namespace InterportCargo.Application.Interfaces;

public interface IEmployeeIdentityService
{
    Task<EmployeeIdentityResult> Authenticate(
        string email,
        string key,
        CancellationToken ct = default);
}

public sealed record EmployeeIdentityResult(
    bool Success,
    Staff? Employee,
    AuthenticationFailure? Failure);

public enum AuthenticationFailure
{
    InvalidKey,
    EmailMismatch,
    EmployeeNotFound,
    NotQuotationOfficer,
    HrUnavailable,
}
