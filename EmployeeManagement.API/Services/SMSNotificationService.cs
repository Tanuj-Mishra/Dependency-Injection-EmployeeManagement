namespace EmployeeManagement.API.Services
{
	public class SMSNotificationService : INotificationService
	{
		public void Send(string msg) 
		{
			Console.WriteLine($"SMS: {msg}");
		}
	}
}