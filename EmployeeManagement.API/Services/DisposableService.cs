namespace EmployeeManagement.API.Services
{
	public class DisposableService : IDisposable
	{
		private Guid InstanceId {get;} = Guid.NewGuid();
		
		public void Dispose()
		{
			Console.WriteLine($"Dispose: {InstanceId}");
		}
	}
}