namespace EmployeeManagement.API.Services
{
	public class EmailNotificationService : INotificationService
	{
		public void Send(string msg) 
		{
			Console.WriteLine($"Email: {msg}");
		}
	}
}