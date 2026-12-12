using InterportCargo.Application.Interfaces;
using InterportCargo.Application.Utils;
using InterportCargo.BusinessLogic.Entities;
using InterportCargo.BusinessLogic.Entities.DTOs;

namespace InterportCargo.Application.Services;

public sealed class HrApiEmployeeIdentityService : IEmployeeIdentityService
{
    private const string FetchEmployeeListEndpoint = "/api/employees";
    
    private readonly HttpClient _httpClient;
    private readonly IEmployeeKeyGenerator _generator;
    private readonly ILogger<HrApiEmployeeIdentityService> _logger;
    private readonly string _hrSystemHost;

    public HrApiEmployeeIdentityService(
        HttpClient httpClient,
        IEmployeeKeyGenerator generator,
        ILogger<HrApiEmployeeIdentityService> logger,
        IConfiguration configuration)
    {
        _httpClient = httpClient;
        _generator = generator;
        _logger = logger; 
        _hrSystemHost = configuration["External:HRSystemHost"] ?? throw new InvalidOperationException("HR API host not configured");
    }

    public async Task<EmployeeIdentityResult> Authenticate(
        string email,
        string key,
        CancellationToken ct = default)
    {
        var employees = await FetchEmployees(ct);
        var employee = FindEmployeeByEmail(employees, email);
        VerifyKey(employee, key);
        
        return BindEmployeeIdentity(employee);
    }

    private async Task<List<EmployeeSummaryDTO>> FetchEmployees(CancellationToken ct)
    {
        var url = $"{_hrSystemHost}{FetchEmployeeListEndpoint}";
        
        return await _httpClient.GetFromJsonAsync<List<EmployeeSummaryDTO>>(url, ct)
            ?? throw new InvalidOperationException("Failed to fetch employee identities");
    }

    private EmployeeSummaryDTO FindEmployeeByEmail(List<EmployeeSummaryDTO> employees, string email)
    {
        var employee = employees.FirstOrDefault(e => e.Email == email);

        if (employee is null)
        {
            throw new UnauthorizedAccessException($"No employee found for email {email}");
            
        }

        return employee;
    }

    private void VerifyKey(EmployeeSummaryDTO employee, string key)
    {
        var expectedKey = _generator.Encode(employee.EmployeeId, employee.Email);

        if (expectedKey != key)
        {
            throw new UnauthorizedAccessException($"Invalid employee key {key}");
        }
    }

    private EmployeeIdentityResult BindEmployeeIdentity(EmployeeSummaryDTO employee)
    {
        var staff = new Staff(
            employee.EmployeeId,
            employee.FirstName,
            employee.LastName,
            employee.Email,
            employee.JobTitle,
            employee.DepartmentName
        );

        return new EmployeeIdentityResult(true, staff, null);
    }
}
