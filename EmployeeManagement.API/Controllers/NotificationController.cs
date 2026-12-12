using EmployeeManagement.API.Services;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeManagement.API.Controller
{
    [ApiController]
    [Route("api/[controller]")]
	public class NotificationController
	{
		public readonly IEnumerable<INotificationService> _notificationService;
		
		public NotificationController(IEnumerable<INotificationService> notificationService)
		{
			_notificationService = notificationService;
		}
		
		[HttpPost("send")]
		public void SendNotification()
		{
            foreach(var notificationService in _notificationService)
            {
                notificationService.Send("work done");
            }
		}
	}
}