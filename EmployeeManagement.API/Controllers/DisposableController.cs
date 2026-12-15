using Microsoft.AspNetCore.Mvc;
using EmployeeManagement.API.Services;

namespace EmployeeManagement.API.Controller
{
	[ApiController]
	[Route("api/[controller]")]
	public class DisposableController : ControllerBase
	{
		private readonly DisposableService _disposableService;
		
		public DisposableController(DisposableService disposableService)
		{
			_disposableService = disposableService;
		}
		
		[HttpGet]
		public ActionResult<Guid> GetInstanceId()
		{
			return Ok(_disposableService.InstanceId);
		}
	}
}