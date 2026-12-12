// using System.ComponentModel.DataAnnotations;

namespace InterportCargo.BusinessLogic.Entities;

public class Staff
{
    public int Id { get; }
    public string FirstName { get; }
    public string LastName { get; }
    public string Email { get; }
    public string JobTitle { get; }
    public string DepartmentName { get; }

    public Staff(int id, string firstName, string lastName, string email, string jobTitle, string departmentName)
    {
        Id = id;
        FirstName = firstName;
        LastName = lastName;
        Email = email;
        JobTitle = jobTitle;
        DepartmentName = departmentName;
    }
}
