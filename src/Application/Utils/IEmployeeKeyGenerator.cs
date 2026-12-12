namespace InterportCargo.Application.Utils;

public interface IEmployeeKeyGenerator
{
    string Encode(int employeeId, string email);
}
