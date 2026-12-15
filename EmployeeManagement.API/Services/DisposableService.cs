namespace EmployeeManagement.API.Services
{
	public class DisposableService : IDisposable
	{
		public Guid InstanceId = Guid.NewGuid();
		
		public void Dispose()
		{
			Console.WriteLine($"Dispose: {InstanceId}");
		}
	}
}