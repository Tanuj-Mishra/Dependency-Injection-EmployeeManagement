using EmployeeManagement.API.Models;
using EmployeeManagement.API.Services;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeManagement.Controllers
{

    [ApiController]
    [Route("api/[controller]")]
    public class EmployeeController : ControllerBase
    {
        [HttpPost]
        public IActionResult AddEmployee([FromBody] Employee employee)
        {
            var employeeService = new EmployeeService();
            employeeService.AddEmployee(employee);
            return Ok();
        }


        [HttpGet]
		public IActionResult GetAllEmployees()
		{
			var employeeService = new EmployeeService();
			return Ok(employeeService.GetAllEmployees());
		}
		
		[HttpGet("{id}")]
		public IActionResult GetEmployeeById(int id)
		{
			var employeeService = new EmployeeService();
			var employee = employeeService.GetEmployeeById(id);

            if(employee == null)
            {
                return NotFound();
            }

            return Ok(employee);
		}
    }
}