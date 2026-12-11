# Day 2 — Dependency Injection, IoC and DIP

## 1. Learning objectives

By the end of Day 2, I should understand:

- What Dependency Injection (DI) is.
- What Inversion of Control (IoC) means.
- What the Dependency Inversion Principle (DIP) states.
- Difference between DI, IoC and DIP.
- Difference between abstraction and concrete implementation.
- Types of Dependency Injection.
- How to implement DI manually without a DI container.
- What a Composition Root is.

---

# 2. Dependency Injection (DI)

## What is Dependency Injection?

Dependency Injection is a technique in which a class receives its dependencies from an external source instead of creating them internally.

### Day 1 implementation

Previously, `EmployeeService` created its own repository:

```csharp
public class EmployeeService
{
    private readonly EmployeeRepository _repository;

    public EmployeeService()
    {
        _repository = new EmployeeRepository();
    }
}
```

Problems:

- The service is responsible for creating its dependency.
- It depends directly on a concrete implementation.
- Replacing the repository requires modifying the service.
- Testing the service independently becomes harder.

### Day 2 implementation

We changed the design:

```csharp
public class EmployeeService
{
    private readonly IEmployeeRepository _repository;

    public EmployeeService(IEmployeeRepository repository)
    {
        _repository = repository;
    }
}
```

Now:

- The service receives its dependency externally.
- It depends on an abstraction.
- It does not create the repository.
- The repository implementation can be replaced without changing the service.

### Comparison

| Day 1 | Day 2 |
|---|---|
| Service creates repository. | Service receives repository. |
| Uses `new EmployeeRepository()`. | Receives `IEmployeeRepository`. |
| Controls dependency creation. | Does not control dependency creation. |
| Depends on concrete implementation. | Depends on abstraction. |

**Key takeaway:** DI separates object creation from object usage.

---

# 3. Inversion of Control (IoC)

## What is IoC?

IoC stands for Inversion of Control.

It is a broader design principle in which control over some responsibility is transferred from a component to an external mechanism or component.

### Understanding through our project

**Without IoC:**

```csharp
public class EmployeeService
{
    private readonly EmployeeRepository _repository;

    public EmployeeService()
    {
        _repository = new EmployeeRepository();
    }
}
```

The service controls the creation of its dependency.

**With IoC:**

```csharp
public class EmployeeService
{
    private readonly IEmployeeRepository _repository;

    public EmployeeService(IEmployeeRepository repository)
    {
        _repository = repository;
    }
}
```

The service no longer controls the creation of its dependency. An external component supplies it.

## How does DI implement IoC?

DI is one technique for implementing IoC.

In our example:

1. `EmployeeService` needs a repository.
2. Instead of creating the repository itself, it declares that requirement through its constructor.
3. External code creates the repository.
4. External code supplies it to the service.

**Key takeaway:** IoC is the principle; DI is a technique used to achieve it.

---

# 4. Dependency Inversion Principle (DIP)

DIP is one of the five SOLID principles.

It states:

1. High-level modules should not depend on low-level modules. Both should depend on abstractions.
2. Abstractions should not depend on details. Details should depend on abstractions.

## Understanding through our project

Consider these components:

- `EmployeeService`: High-level module because it contains business logic.
- `EmployeeRepository`: Low-level module because it handles data access.
- `IEmployeeRepository`: Abstraction between the two.

### Before DIP-oriented refactoring

```text
EmployeeService
       |
       | depends directly on
       v
EmployeeRepository
```

The high-level service depends directly on the lower-level implementation.

### After DIP-oriented refactoring

```text
EmployeeService
       |
       | depends on
       v
IEmployeeRepository
       ^
       | implements
       |
EmployeeRepository
```

Now both components are connected through an abstraction.

## Why is DIP useful?

Suppose we have multiple repository implementations:

```text
IEmployeeRepository
       ^
       |
       +---- EmployeeRepository
       |
       +---- InMemoryEmployeeRepository
       |
       +---- SqlEmployeeRepository
```

`EmployeeService` does not need to know which implementation is being used.

It only needs the contract defined by `IEmployeeRepository`.

**Key takeaway:** DIP reduces dependency on concrete implementations by introducing abstractions.

---

# 5. Difference between DI, IoC and DIP

These three concepts are related but not interchangeable.

| Concept | Category | Main idea |
|---|---|---|
| IoC | Design principle | Transfer control outside a component. |
| DI | Design technique | Supply dependencies from outside. |
| DIP | SOLID principle | Depend on abstractions rather than concrete implementations. |

### Important distinction

DI does not automatically guarantee DIP.

For example:

```csharp
public EmployeeService(EmployeeRepository repository)
{
    // ...
}
```

This is Dependency Injection because the repository is supplied externally. However, the service still depends on the concrete `EmployeeRepository` class. Therefore, it does not follow the abstraction-oriented guidance of DIP.

A better design is:

```csharp
public EmployeeService(IEmployeeRepository repository)
{
    // ...
}
```

---

# 6. Types of Dependency Injection

There are three commonly discussed types of DI.

## A. Constructor Injection

The dependency is supplied through the constructor.

```csharp
public class EmployeeService
{
    private readonly IEmployeeRepository _repository;

    public EmployeeService(IEmployeeRepository repository)
    {
        _repository = repository;
    }
}
```

### Advantages

- Dependencies are explicit.
- Required dependencies must be provided during construction.
- Dependencies can be stored in readonly fields.
- Easy to test by supplying fake or mock implementations.
- Helps ensure that an object is constructed in a valid state.

**Usage:** Preferred for required dependencies in most ASP.NET Core applications.

## B. Property Injection

The dependency is supplied through a property.

```csharp
public class EmployeeService
{
    public IEmployeeRepository? Repository { get; set; }
}
```

The property is assigned after the object is constructed.

### Potential problems

- The dependency may not be assigned.
- The object can exist in an invalid state.

**Usage:** Sometimes useful for optional dependencies or framework-specific scenarios. It is not the usual built-in ASP.NET Core constructor-injection pattern.

## C. Method Injection

The dependency is supplied through a method parameter.

```csharp
public void GenerateReport(IReportRepository repository)
{
    // Use repository here.
}
```

### Advantages

- Dependency is supplied only when required.
- Useful when a dependency is needed for one specific operation.

**Usage:** Appropriate for operation-specific dependencies.

## Comparison

| Constructor Injection | Property Injection | Method Injection |
|---|---|---|
| Constructor parameter | Property | Method parameter |
| Required dependencies | Often optional dependencies | Operation-specific dependencies |
| Available throughout object lifetime | Available after assignment | Available during method execution |
| Generally preferred | Less commonly used | Useful for specific operations |

## Why is constructor injection generally preferred?

In most applications, dependencies are:

1. Required by the class.
2. Used throughout the class's lifetime.

Constructor injection makes these requirements explicit and ensures that the dependencies are supplied when the object is created.

---

# 7. Practical implementation — Employee Management API

## Step 1: Introduce an abstraction

File: `Repositories/IEmployeeRepository.cs`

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

The interface defines the contract for employee repository operations.

## Step 2: Implement the abstraction

File: `Repositories/EmployeeRepository.cs`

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

The repository implements the contract and provides the actual functionality.

## Step 3: Apply constructor injection

File: `Services/EmployeeService.cs`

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

Important observations:

- The service depends on `IEmployeeRepository`.
- The repository is received through the constructor.
- The service does not create the repository.
- The service's business operations remain unchanged.

## Step 4: Implement manual Dependency Injection

File: `Controllers/EmployeeController.cs`

```csharp
using EmployeeManagement.API.Models;
using EmployeeManagement.API.Services;
using EmployeeManagement.API.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeManagement.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class EmployeeController : ControllerBase
    {
        private readonly EmployeeService _employeeService =
            new EmployeeService(new EmployeeRepository());

        [HttpPost]
        public IActionResult AddEmployee([FromBody] Employee employee)
        {
            _employeeService.AddEmployee(employee);
            return Ok();
        }

        [HttpGet]
        public IActionResult GetAllEmployees()
        {
            return Ok(_employeeService.GetAllEmployees());
        }

        [HttpGet("{id}")]
        public IActionResult GetEmployeeById(int id)
        {
            var employee = _employeeService.GetEmployeeById(id);

            if (employee == null)
            {
                return NotFound();
            }

            return Ok(employee);
        }
    }
}
```

### What happens here?

```csharp
new EmployeeService(new EmployeeRepository());
```

This expression performs two operations:

1. Creates an `EmployeeRepository` object.
2. Passes that object to the `EmployeeService` constructor.

This is manual Dependency Injection.

No built-in DI container is being used yet.

---

# 8. Composition Root

## What is a Composition Root?

A Composition Root is the place in an application where dependencies are assembled and objects are wired together.

In our Day 2 implementation, the controller temporarily performs this responsibility:

```csharp
new EmployeeService(new EmployeeRepository());
```

It knows which concrete repository to create and supplies it to the service.

This is a temporary arrangement for learning manual DI.

In a typical ASP.NET Core application, the composition root is generally configured in `Program.cs`, where services are registered with the built-in DI container.

We will explore this in Day 3.

---

# 9. Practical experiment — Multiple implementations

To verify that `EmployeeService` depends on an abstraction rather than a concrete implementation, we introduced another repository implementation:

```csharp
public class InMemoryEmployeeRepository : IEmployeeRepository
{
    // Implement the same three methods.
}
```

We then changed the controller's object creation:

```csharp
private readonly EmployeeService _employeeService =
    new EmployeeService(new InMemoryEmployeeRepository());
```

### Observation

We did not need to modify `EmployeeService`.

Why?

Because both repository implementations satisfy the `IEmployeeRepository` contract.

The service only knows about the abstraction.

This demonstrates the practical benefit of programming against abstractions.

---

# 10. Day 2 architecture

The dependency structure after our changes:

```text
EmployeeController
       |
       | Creates and supplies dependencies
       |
       +----------------------+
       |                      |
       v                      v
EmployeeService       EmployeeRepository
       |                      |
       |                      |
       v                      |
IEmployeeRepository <--------+
       ^
       |
       | Implements
       |
EmployeeRepository
```

More simply:

```text
EmployeeController
       |
       | supplies repository
       v
EmployeeService
       |
       | depends on abstraction
       v
IEmployeeRepository
       ^
       |
EmployeeRepository
```

### What improved?

- The service no longer creates its repository.
- The service depends on an abstraction.
- Different repository implementations can be substituted.
- Object creation responsibility has moved outside the service.

### What is still not ideal?

- The controller is still responsible for object creation.
- The controller knows concrete implementations.
- Object creation can become complicated as dependencies increase.
- We have not introduced a DI container.
- Object lifetimes are not centrally managed.

These limitations motivate the next learning section.

---

# 11. Interview questions and answers

### Q1. What is Dependency Injection?

Dependency Injection is a technique in which a class receives its dependencies from an external source rather than creating them internally.

### Q2. What is IoC?

IoC stands for Inversion of Control. It is a principle where control over certain responsibilities is transferred from a component to an external mechanism or component.

### Q3. How does DI implement IoC?

DI transfers the responsibility of creating dependencies outside the consuming class and supplies those dependencies externally.

### Q4. What is DIP?

DIP is one of the SOLID principles. It states that high-level modules should not depend on low-level modules; both should depend on abstractions. Abstractions should not depend on details; details should depend on abstractions.

### Q5. What is the difference between DI and DIP?

DIP is a design principle that guides dependency structure. DI is a technique for supplying dependencies externally.

### Q6. Does using an interface mean we have implemented DI?

No. Using an interface introduces an abstraction, but DI requires that the dependency be supplied externally rather than created internally.

### Q7. Can we implement DI without a DI container?

Yes. We can manually create the required objects and pass them through constructors. This is manual Dependency Injection.

### Q8. Why is constructor injection preferred?

Because dependencies are usually required throughout the object's lifetime. Constructor injection makes them explicit and ensures they are supplied during object creation.

### Q9. What is a Composition Root?

It is the central location where application dependencies are assembled and objects are wired together.

### Q10. Does DI automatically guarantee DIP?

No. A class can receive a concrete implementation(i.e. it has defined class in its input paramater instead of abstraction) through constructor injection and still depend on that concrete implementation. To follow DIP, it should generally depend on an abstraction.

---

# 12. Day 2 key takeaways

1. DI separates object creation from object usage.
2. IoC is the broader principle of transferring control.
3. DI is one technique for implementing IoC.
4. DIP is a SOLID design principle.
5. DI and DIP are related but not interchangeable.
6. Constructor injection is generally preferred for required dependencies.
7. Property injection and method injection are alternative approaches.
8. Manual DI is possible without a DI container.
9. The Composition Root is where dependencies are assembled.
10. We have moved object creation responsibility from `EmployeeService` to `EmployeeController`, but have not eliminated manual object creation from the application.

---

# 13. Day 2 practical checkpoint

At the end of Day 2, the application has:

- An `IEmployeeRepository` abstraction.
- An `EmployeeRepository` implementing the abstraction.
- An `EmployeeService` receiving its repository through constructor injection.
- An `EmployeeController` manually constructing and supplying dependencies.
- An understanding of DI, IoC, DIP and injection types.
- An experiment demonstrating that multiple implementations can be substituted without changing the service.

**Important:** This implementation is intentionally manual. Do not replace it with built-in DI registration yet. That is the focus of Day 3.

## Next: Day 3 — ASP.NET Core Built-in DI Container

Topics:

- Why manual DI becomes difficult as an application grows.
- What a DI container does.
- `IServiceCollection`.
- `IServiceProvider`.
- Service registration and resolution.
- How ASP.NET Core automatically injects dependencies into controllers.