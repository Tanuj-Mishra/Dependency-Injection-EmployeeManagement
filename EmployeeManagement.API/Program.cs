using EmployeeManagement.API.Repositories;
using EmployeeManagement.API.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();

builder.Services.AddScoped<IEmployeeRepository, EmployeeRepository>();
builder.Services.AddScoped<IEmployeeRepository, InMemoryEmployeeRepository>();
builder.Services.AddScoped<EmployeeService>();

builder.Services.AddScoped<INotificationService, SMSNotificationService>();
builder.Services.AddScoped<INotificationService, EmailNotificationService>();

builder.Services.AddSingleton<LifeTimeDemoService>();

builder.Services.AddScoped<RequestContextService>();
builder.Services.AddScoped<ApplicationService>();
builder.Services.AddScoped<DisposableService>();

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();



// foreach(var descriptor in builder.Services)
// {
// 	Console.WriteLine($"Service Type: {descriptor.ServiceType.Name}\nImplementation Type: {descriptor.ImplementationType?.Name}\nLife Time: {descriptor.Lifetime}\n");
// }

var app = builder.Build();

using(var scope1 = app.Services.CreateScope())
{
	var service1 = scope1.ServiceProvider.GetRequiredService<RequestContextService>();
	Console.WriteLine($"Scope 1: {service1.InstanceId}");
}
using(var scope2 = app.Services.CreateScope())
{
	var service2 = scope2.ServiceProvider.GetRequiredService<RequestContextService>();
	Console.WriteLine($"Scope 2: {service2.InstanceId}");
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
