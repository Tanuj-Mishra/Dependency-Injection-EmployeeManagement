using EmployeeManagement.API.Models;

namespace EmployeeManagement.API.Repositories
{
    public class InMemoryEmployeeRepository : IEmployeeRepository
    {
        private readonly List<Employee> _employees = new();

        public void AddEmployee(Employee employee)
        {
            employee.Id = _employees.Count + 1; // Assign a unique ID based on the current count
            _employees.Add(employee);
        }

        public List<Employee> GetAll()
        {
            return _employees;
        }

        public Employee? GetById(int id)
        {
            return _employees.FirstOrDefault(e => e.Id == id);
        }
    }
}