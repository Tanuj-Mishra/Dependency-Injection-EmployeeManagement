using EmployeeManagement.API.Services;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeManagement.API.Controller
{
	[ApiController]
	[Route("api/[controller]")]
	public class LifeTimeDemoController : ControllerBase
	{
		private readonly LifeTimeDemoService _lifeTimeService1;
		private readonly LifeTimeDemoService _lifeTimeService2;
		
		public LifeTimeDemoController(LifeTimeDemoService lifeTimeService1, LifeTimeDemoService lifeTimeService2)
		{
			_lifeTimeService1 = lifeTimeService1;
			_lifeTimeService2 = lifeTimeService2;
		}
		
		[HttpGet]
		public IActionResult Get() 
		{
            return Ok(
                new
                {
                    Instance1 = _lifeTimeService1,
                    Instance2 = _lifeTimeService2,
                    AreSame = ReferenceEquals(_lifeTimeService1, _lifeTimeService2)
                }
			);
		}
		
	}
}