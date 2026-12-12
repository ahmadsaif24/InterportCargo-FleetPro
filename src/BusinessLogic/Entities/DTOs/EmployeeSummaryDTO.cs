namespace InterportCargo.BusinessLogic.Entities.DTOs;

internal sealed record EmployeeSummaryDTO(
    int EmployeeId,
    string FirstName,
    string LastName,
    string Email,
    string JobTitle,
    string DepartmentName
);