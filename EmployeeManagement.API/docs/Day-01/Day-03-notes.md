# Day 3 — ASP.NET Core Built-in Dependency Injection Container

## Learning Objectives

By the end of this chapter, you should understand:

1. Why a DI container is needed.
2. What a DI container does.
3. What `IServiceCollection` and `IServiceProvider` are.
4. The difference between registration and resolution.
5. How ASP.NET Core automatically injects dependencies into controllers.
6. The difference between `GetService()` and `GetRequiredService()`.
7. How service lifetimes affect object instances.

---

# 1. Why Do We Need a DI Container?

In Day 2, we implemented manual Dependency Injection.

```csharp
public class EmployeeController : ControllerBase
{
    private readonly EmployeeService _employeeService;

    public EmployeeController()
    {
        _employeeService = new EmployeeService(
            new EmployeeRepository()
        );
    }
}
```

This approach works, but consider a larger application.

Suppose `EmployeeService` requires:

- EmployeeRepository
- EmailService
- EmployeeValidator
- NotificationService

And some of these classes have their own dependencies.

We would need to manually construct the entire dependency tree.

### Dependency graph

```text
EmployeeController
       |
       v
EmployeeService
       |
       +---- EmployeeRepository
       |          |
       |          +---- DatabaseConnection
       |
       +---- EmailService
       |
       +---- EmployeeValidator
       |
       +---- NotificationService
```

As the application grows:

- Object creation becomes complicated.
- Dependency construction is repeated.
- Changing implementations requires modifying construction code.
- Managing object lifetimes becomes difficult.

### Solution: DI Container

A DI container automates dependency registration, creation and resolution.

Instead of manually creating objects, we register the required services and allow the container to construct them.

---

# 2. What Is a DI Container?

A Dependency Injection Container is a mechanism responsible for managing registered dependencies and providing the required objects to consuming classes.

### Responsibilities

1. **Registration:** Maintains information about which implementation belongs to which abstraction.
2. **Object creation:** Creates requested objects.
3. **Dependency resolution:** Examines constructors and resolves their dependencies recursively.
4. **Dependency injection:** Supplies dependencies to constructors.
5. **Lifetime management:** Manages instances according to their registered lifetimes.

### Example

```csharp
builder.Services.AddScoped<
    IEmployeeRepository,
    EmployeeRepository
>();
```

This tells the container:

Whenever a class requests `IEmployeeRepository`, provide an instance of `EmployeeRepository`, subject to the registered lifetime.

---

# 3. Important Interfaces

ASP.NET Core's built-in DI system primarily uses two interfaces:

- `IServiceCollection`
- `IServiceProvider`

## 3.1 IServiceCollection

### What?

`IServiceCollection` represents a collection of service registrations.

### Why?

We need a place to tell the DI container which services and implementations are available, note it tells both services as well as specific implementation of an abstraction which is to be used.

### How?

In `Program.cs`:

```csharp
var builder = WebApplication.CreateBuilder(args);
```

The `builder.Services` property represents the service collection.

We register services using it.

```csharp
builder.Services.AddScoped<IEmployeeRepository, EmployeeRepositor>();
builder.Services.AddScoped<EmployeeService>();
```

### Key points

- Used for registering services.
- Stores service registration information.
- Defines which implementation should be used.
- Does not mean every registered object is immediately created.

Think of it as a list of instructions for the DI container.

## 3.2 IServiceProvider

### What?

`IServiceProvider` is the interface used to resolve registered services.

### Why?

When a class needs an object, the container needs a mechanism to find and provide the requested dependency.

### How?

For example:

```csharp
var service = app.Services.GetRequiredService<EmployeeService>();
```

Here:

- `app.Services` provides access to the application's service provider.
- `GetRequiredService<EmployeeService>()` requests an EmployeeService instance.
- The provider resolves its registered constructor dependencies.

### Key points

- Used for dependency resolution.
- Provides requested service instances.
- Resolves constructor dependencies recursively.
- Works according to registered service lifetimes.

## 3.3 Difference between IServiceCollection and IServiceProvider

| IServiceCollection | IServiceProvider |
|---|---|
| Registers services. | Resolves services. |
| Defines what implementation to use. | Provides requested instances. |
| Used during service configuration. | Used when services are requested. |
| Example: `builder.Services` | Example: `app.Services` |

**Remember:**

- `IServiceCollection` = Registration
- `IServiceProvider` = Resolution

---

# 4. Registration vs Resolution

These are two fundamental DI concepts.

## 4.1 Registration

Registration means telling the container which implementation should be used when a particular dependency is requested.

Example:

```csharp
builder.Services.AddScoped<
    IEmployeeRepository,
    EmployeeRepository
>();
```

This registration establishes the relationship:

```text
IEmployeeRepository
        |
        v
EmployeeRepository
```

## 4.2 Resolution

Resolution means requesting a registered service from the container.

Example:

```csharp
var repository = app.Services
    .GetRequiredService<IEmployeeRepository>();
```

The provider checks the registrations and provides the appropriate instance.

## 4.3 Complete flow

```text
SERVICE REGISTRATION
        |
        v
IServiceCollection
        |
        v
Application builds its service provider
        |
        v
SERVICE RESOLUTION
        |
        v
IServiceProvider
        |
        v
Requested service instance
```

Important distinction:

Registration defines how a dependency can be provided. Resolution is the process of actually providing it.

---

# 5. Integrating the Built-in DI Container

We integrated the container into the Employee Management API.

## 5.1 Project structure

```text
EmployeeManagement.API/
│
├── Controllers/
│   └── EmployeeController.cs
│
├── Models/
│   └── Employee.cs
│
├── Repositories/
│   ├── IEmployeeRepository.cs
│   └── EmployeeRepository.cs
│
├── Services/
│   └── EmployeeService.cs
│
└── Program.cs
```

## 5.2 Repository abstraction

`Repositories/IEmployeeRepository.cs`

```csharp
using EmployeeManagement.API.Models;

namespace EmployeeManagement.API.Repositories
{
    public interface IEmployeeRepository
    {
        void AddEmployee(Employee employee);
        List<Employee> GetAll();
        Employee? GetById(int id);
    }
}
```

## 5.3 Repository implementation

`Repositories/EmployeeRepository.cs`

```csharp
using EmployeeManagement.API.Models;

namespace EmployeeManagement.API.Repositories
{
    public class EmployeeRepository : IEmployeeRepository
    {
        private readonly List<Employee> _employees = new();

        public void AddEmployee(Employee employee)
        {
            employee.Id = _employees.Count + 1;
            _employees.Add(employee);
        }

        public List<Employee> GetAll()
        {
            return _employees;
        }

        public Employee? GetById(int id)
        {
            return _employees.FirstOrDefault(e => e.Id == id);
        }
    }
}
```

## 5.4 Application service

`Services/EmployeeService.cs`

```csharp
using EmployeeManagement.API.Models;
using EmployeeManagement.API.Repositories;

namespace EmployeeManagement.API.Services
{
    public class EmployeeService
    {
        private readonly IEmployeeRepository _employeeRepository;

        public EmployeeService(IEmployeeRepository employeeRepository)
        {
            _employeeRepository = employeeRepository;
        }

        public void AddEmployee(Employee employee)
        {
            _employeeRepository.AddEmployee(employee);
        }

        public List<Employee> GetAllEmployees()
        {
            return _employeeRepository.GetAll();
        }

        public Employee? GetEmployeeById(int id)
        {
            return _employeeRepository.GetById(id);
        }
    }
}
```

Notice that `EmployeeService` depends on the abstraction `IEmployeeRepository`, not the concrete implementation.

It does not create its own repository.

## 5.5 Register services in Program.cs

```csharp
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

builder.Services.AddScoped<
    IEmployeeRepository,
    EmployeeRepository
>();

builder.Services.AddScoped<EmployeeService>();

builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
```

Important registrations:

```csharp
builder.Services.AddScoped<
    IEmployeeRepository,
    EmployeeRepository
>();
```

Registers the interface-to-implementation mapping.

```csharp
builder.Services.AddScoped<EmployeeService>();
```

Registers EmployeeService.

Now the container knows how to construct both objects.

## 5.6 Constructor injection in EmployeeController

Previously, we manually constructed the dependency graph.

```csharp
private readonly EmployeeService _employeeService =
    new EmployeeService(
        new EmployeeRepository()
    );
```

After integrating the DI container:

```csharp
public class EmployeeController : ControllerBase
{
    private readonly EmployeeService _employeeService;

    public EmployeeController(EmployeeService employeeService)
    {
        _employeeService = employeeService;
    }

    // Existing API actions
}
```

The controller declares its dependency.

ASP.NET Core automatically provides the required EmployeeService through constructor injection.

The controller no longer needs to know how EmployeeService or EmployeeRepository is constructed.

---

# 6. Complete Dependency Resolution Flow

When an HTTP request arrives at:

```http
GET /api/employee
```

The following process occurs:

1. HTTP request arrives.
2. ASP.NET Core identifies EmployeeController.
3. EmployeeController requires EmployeeService through its constructor.
4. DI container checks whether EmployeeService is registered.
5. Container examines the EmployeeService constructor.
6. It discovers that EmployeeService requires IEmployeeRepository.
7. Container checks the registration for IEmployeeRepository.
8. It finds EmployeeRepository as the registered implementation.
9. Container creates the required repository instance according to its lifetime.
10. Container creates EmployeeService and supplies the repository.
11. ASP.NET Core supplies EmployeeService to EmployeeController.
12. Controller executes the requested action.

### Diagram

```text
HTTP Request
     |
     v
EmployeeController
     |
     | Requires EmployeeService
     v
DI Container
     |
     | Finds EmployeeService registration
     v
EmployeeService constructor
     |
     | Requires IEmployeeRepository
     v
DI Container
     |
     | Finds IEmployeeRepository registration
     v
EmployeeRepository
     |
     v
EmployeeService created
     |
     v
EmployeeController receives EmployeeService
```

This process is called dependency resolution.

---

# 7. GetService() vs GetRequiredService()

Both methods are used to resolve services through `IServiceProvider`.

```csharp
var service = app.Services.GetService<EmployeeService>();
var service = app.Services.GetRequiredService<EmployeeService>();
```

| GetService<T>() | GetRequiredService<T>() |
|---|---|
| Resolves a registered service. | Resolves a registered service. |
| Returns null if unavailable. | Throws if unavailable. |
| Useful when a dependency is optional. | Useful when a dependency is required. |

### Important

These methods demonstrate service resolution, but we generally should not manually resolve controller dependencies.

Prefer constructor injection for required dependencies.

---

# 8. Understanding Service Lifetimes

We used `AddScoped()` during implementation.

However, the experiment demonstrated that the lifetime of a service affects whether objects are reused.

ASP.NET Core has three commonly used service lifetimes.

| Lifetime | Instance creation |
|---|---|
| Transient | New instance every time it is requested. |
| Scoped | One instance per scope. |
| Singleton | One instance for the application's lifetime. |

For an ASP.NET Core web application, a scope is typically created for each HTTP request.

We will study these lifetimes in depth on Days 5 and 6.

---

# 9. Practical Experiment — Scoped vs Singleton

## Problem

After integrating DI, we tested the following endpoints:

1. POST `/api/employee`
2. GET `/api/employee`

We received an empty list from GET even after POST succeeded.

## Reason

Our repository uses an in-memory list:

```csharp
private readonly List<Employee> _employees = new();
```

The repository instance is responsible for maintaining this list.

We initially registered:

```csharp
builder.Services.AddScoped<
    IEmployeeRepository,
    EmployeeRepository
>();

builder.Services.AddScoped<EmployeeService>();
```

### What happens with Scoped?

**POST request**

```text
New HTTP Request
       |
       v
New EmployeeRepository
       |
       v
New List<Employee> []
       |
       v
Add Employee
       |
       v
List contains Employee
       |
       v
Request ends
```

**GET request**

```text
New HTTP Request
       |
       v
New EmployeeRepository
       |
       v
New List<Employee> []
       |
       v
GetAll()
       |
       v
Returns []
```

Each request gets a different scoped repository instance.

Therefore, the in-memory list is not preserved between requests.

## Singleton experiment

We temporarily changed registrations to:

```csharp
builder.Services.AddSingleton<
    IEmployeeRepository,
    EmployeeRepository
>();

builder.Services.AddSingleton<EmployeeService>();
```

Now:

```text
POST Request
     |
     v
Shared EmployeeRepository
     |
     v
Add Employee
     |
     v
Employee stored in shared list


GET Request
     |
     v
Same EmployeeRepository
     |
     v
Same list
     |
     v
Employee returned
```

The GET request returned the previously added employee.

After the experiment, we reverted the registrations to `AddScoped()`.

## Conclusion

| Scoped | Singleton |
|---|---|
| New instance per scope. | One instance for application lifetime. |
| New list for each HTTP request. | Same list shared across requests. |
| Data not preserved in our in-memory example. | Data remains available in our in-memory example. |

**Important:** This was a learning experiment, not a recommendation to use Singleton for an in-memory repository.

A singleton is shared across concurrent requests. Our `List<Employee>` is not thread-safe, and singleton services must be designed carefully.

In real applications, persistent employee data should generally be stored in a database.

---

# 10. Understanding the Term "Service"

The word Service is used in two different contexts.

## A. Application Service

Example:

```csharp
EmployeeService
```

This is an application-level class containing business logic and coordinating operations.

It is stored in our project under:

```text
Services/
    EmployeeService.cs
```

The Services directory is simply a folder used to organize the code.

## B. DI Service

In ASP.NET Core DI terminology, a service is any object registered with the DI container.

For example:

```csharp
builder.Services.AddScoped<
    IEmployeeRepository,
    EmployeeRepository
>();

builder.Services.AddScoped<EmployeeService>();
```

Both EmployeeRepository and EmployeeService are DI services.

A repository can be a DI service even though it is stored in the Repositories folder.

### Difference

| Term | Meaning |
|---|---|
| Services folder | Project organization |
| EmployeeService class | Application/business service |
| DI service | Any object registered with the DI container |

---

# 11. Common Mistakes and Important Points

1. Registering an interface without providing an implementation mapping.
2. Forgetting to register a required service.
3. Assuming registration immediately creates an object.
4. Confusing service registration with dependency resolution.
5. Manually constructing dependencies inside controllers even after integrating the DI container.
6. Confusing application services with DI services.
7. Assuming Scoped means one instance for the entire application.
8. Assuming Singleton creates a new instance for every request.
9. Using Singleton carelessly with mutable, non-thread-safe objects.

### Important takeaway

Registration tells the container how to create a dependency.

Resolution is the process of creating and supplying the requested dependency.

---

# 12. Day 3 — What / Why / How / When Summary

| Concept | What | Why | How |
|---|---|---|---|
| DI Container | Dependency management mechanism | Automates object creation and dependency resolution | Built-in ASP.NET Core DI |
| IServiceCollection | Registration collection | Defines available services | `builder.Services` |
| IServiceProvider | Service resolver | Provides requested objects | `app.Services` |
| Registration | Mapping of service to implementation | Makes dependencies available | `AddScoped()` |
| Resolution | Obtaining a service instance | Supplies dependencies to consumers | Constructor injection or provider |
| Constructor Injection | Supplying dependencies through a constructor | Makes dependencies explicit | Constructor parameters |
| Service Lifetime | Defines instance reuse | Controls object creation and sharing | Transient, Scoped, Singleton |

---

# 13. Interview Questions and Answers

### Q1. What is a DI container?

A DI container is a mechanism that manages dependency registration, object creation, dependency resolution and service lifetimes.

### Q2. Why do we need a DI container?

It automates dependency construction and resolution, reduces manual object creation and centralizes dependency configuration.

### Q3. What is IServiceCollection?

IServiceCollection is the collection used to register services and define their implementations and lifetimes.

### Q4. What is IServiceProvider?

IServiceProvider is used to resolve registered services and provide the required instances.

### Q5. What is the difference between IServiceCollection and IServiceProvider?

IServiceCollection handles service registration, whereas IServiceProvider handles service resolution.

### Q6. What is dependency registration?

It is the process of telling the DI container which implementation should be provided when a particular service or abstraction is requested.

### Q7. What is dependency resolution?

It is the process of obtaining a requested service instance and resolving its required dependencies.

### Q8. How does ASP.NET Core inject dependencies into controllers?

ASP.NET Core uses its built-in DI container. When a controller is needed, the container examines its constructor, resolves the registered dependencies and supplies them through constructor injection.

### Q9. What happens when a required service is not registered?

The container cannot resolve the dependency. When the service is required through constructor injection, an exception is thrown during activation.

### Q10. What is the difference between GetService and GetRequiredService?

GetService returns null if a service is unavailable. GetRequiredService throws an exception if the service cannot be resolved.

### Q11. Does registering an interface mean its object is immediately created?

No. Registration defines how the service should be provided. Object creation occurs when the service is resolved, subject to its lifetime.

### Q12. Can a repository be a DI service?

Yes. Any object registered with the DI container can be considered a DI service, including repositories, application services and framework services.

### Q13. What is the difference between manual DI and container-based DI?

In manual DI, the developer creates objects and supplies dependencies explicitly. In container-based DI, the developer registers dependencies and the container manages their creation and resolution.

---

# 14. Day 3 Practical Checklist

- [x] Understand why a DI container is required.
- [x] Understand the responsibility of the DI container.
- [x] Understand IServiceCollection.
- [x] Understand IServiceProvider.
- [x] Understand registration vs resolution.
- [x] Register EmployeeRepository in Program.cs.
- [x] Register EmployeeService in Program.cs.
- [x] Apply constructor injection in EmployeeController.
- [x] Build and test the API.
- [x] Experiment with Scoped and Singleton.
- [x] Understand the difference between application service and DI service.
- [x] Answer the checkpoint questions.

---

# 15. Day 3 Final Takeaways

1. DI container automates dependency creation and resolution.
2. IServiceCollection is responsible for registration.
3. IServiceProvider is responsible for resolution.
4. Constructor injection declares the dependencies a class requires.
5. The container recursively resolves constructor dependencies.
6. The controller no longer needs to construct EmployeeService manually.
7. Registration does not necessarily mean immediate object creation.
8. Service lifetime determines how instances are created and reused.
9. A repository is also a DI service when registered with the container.
10. Dependency Injection is a technique; the DI container is the mechanism that automates it.
