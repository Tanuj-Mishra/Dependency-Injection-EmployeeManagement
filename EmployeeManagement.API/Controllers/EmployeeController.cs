using EmployeeManagement.API.Controller;
using EmployeeManagement.API.Models;
using EmployeeManagement.API.Services;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeManagement.API.Controllers
{

    [ApiController]
    [Route("api/[controller]")]
    public class EmployeeController : ControllerBase
    {
		
		private readonly EmployeeService _employeeService;
		
		public EmployeeController(EmployeeService employeeService) 
		{
			_employeeService = employeeService;
		}
		
        [HttpPost]
        public IActionResult AddEmployee([FromBody] Employee employee)
        {
            _employeeService.AddEmployee(employee);
            return Ok();
        }


        [HttpGet]
		public IActionResult GetAllEmployees()
		{
			return Ok(_employeeService.GetAllEmployees());
		}
		
		[HttpGet("{id}")]
		public IActionResult GetEmployeeById(int id)
		{
			var employee = _employeeService.GetEmployeeById(id);

            if(employee == null)
            {
                return NotFound();
            }

            return Ok(employee);
		}
    }
}