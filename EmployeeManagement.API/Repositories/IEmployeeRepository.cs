using EmployeeManagement.API.Models;

namespace EmployeeManagement.API.Repositories
{
    public interface IEmployeeRepository
    {
		void AddEmployee(Employee employee);
		List <Employee> GetAll();
		Employee? GetById(int id);
    }
}