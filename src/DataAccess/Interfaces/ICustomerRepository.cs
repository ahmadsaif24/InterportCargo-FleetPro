using InterportCargo.BusinessLogic.Entities;

namespace InterportCargo.DataAccess.Interfaces;

public interface ICustomerRepository
{
    List<Customer> GetAll();
    Customer? GetById(int id);
    void Add(Customer customer);
    void Update(Customer customer);
    void Delete(int id);
}
