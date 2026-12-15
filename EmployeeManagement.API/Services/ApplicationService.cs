namespace EmployeeManagement.API.Services
{
	public class ApplicationService
	{
		private readonly RequestContextService _requestContextService;
		
		public ApplicationService(RequestContextService requestContextService)
		{
			_requestContextService = requestContextService;
		}
		
		public Guid GetRequestContextId()
		{
			return _requestContextService.InstanceId;
		}
	}
}