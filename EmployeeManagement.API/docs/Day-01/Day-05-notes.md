# Day 5 — Dependency Injection Lifetimes

## 1. Learning Objectives

By the end of this chapter, we should understand:

1. What is a DI service lifetime?
2. What are Transient, Scoped and Singleton?
3. How does the DI container manage service instances?
4. How do lifetimes behave across multiple resolutions and HTTP requests?
5. When should we use each lifetime?
6. What are the risks of sharing mutable state through Singleton services?

---

# 2. What Are DI Lifetimes?

## What?

A DI lifetime defines how long a service instance is reused by the Dependency Injection container.

When registering a service, we tell the container how it should manage the lifetime of that service.

ASP.NET Core provides three primary lifetimes:

| Lifetime | Registration method | Instance behavior |
|---|---|---|
| Transient | `AddTransient()` | New instance every time it is resolved |
| Scoped | `AddScoped()` | One instance per scope |
| Singleton | `AddSingleton()` | One instance for the application's lifetime |

## Why do we need lifetimes?

Imagine an application with the following dependency graph:

```text
EmployeeController
       |
       v
 EmployeeService
       |
       v
EmployeeRepository
```

The DI container is responsible for creating these objects.

However, we need to decide:

- Should a new repository be created every time it is requested?
- Should the same repository be reused within one HTTP request?
- Should one repository instance be shared across the entire application?

DI lifetimes answer these questions.

---

# 3. Transient Lifetime

## What?

A new instance is created every time the service is resolved from the DI container.

## How?

Registration:

```csharp
builder.Services.AddTransient<
    IEmployeeRepository,
    EmployeeRepository
>();
```

Conceptually:

```text
Service A ───────> Repository Instance 1

Service B ───────> Repository Instance 2

Service C ───────> Repository Instance 3
```

Each resolution gets a different instance.

## When to use it?

- Lightweight services.
- Stateless services.
- Services that do not need to maintain shared state.
- Operations where creating a new object is inexpensive.

Example: A simple formatting or calculation service.

## Important

Transient does not mean the object is destroyed immediately after the method finishes.

The DI container manages disposal of transient services that it creates and that implement `IDisposable` or `IAsyncDisposable`.

---

# 4. Scoped Lifetime

## What?

One instance is created per scope.

In ASP.NET Core web applications, a scope is typically created for each HTTP request.

## How?

Registration:

```csharp
builder.Services.AddScoped<
    IEmployeeRepository,
    EmployeeRepository
>();
```

Consider two HTTP requests:

```text
HTTP Request 1
       |
       v
Repository Instance A
       |
       +---- Service A
       |
       +---- Service B


HTTP Request 2
       |
       v
Repository Instance B
       |
       +---- Service A
       |
       +---- Service B
```

Within one request, multiple consumers resolving the same scoped service receive the same instance.

A subsequent HTTP request receives a different instance.

## When to use it?

- Database operations.
- Entity Framework Core DbContext.
- Repositories working within a request.
- Services that need to share state within one request.

This is why `AddScoped()` is commonly used for repositories and application services in ASP.NET Core.

## Important

Scoped means one instance per scope, not necessarily one instance per HTTP request in every application.

ASP.NET Core normally creates a scope for each HTTP request, but applications can also create scopes manually.

---

# 5. Singleton Lifetime

## What?

Only one instance is created and reused throughout the application's lifetime.

## How?

Registration:

```csharp
builder.Services.AddSingleton<
    IEmployeeRepository,
    EmployeeRepository
>();
```

Conceptually:

```text
             Application
                  |
                  v
       Singleton Repository
                  |
                  v
           One Instance
                  |
          +-------+-------+
          |       |       |
          v       v       v
       Request  Request  Request
          1       2       3
```

All requests share the same object.

## When to use it?

- Application-wide configuration or metadata.
- Stateless services that are safe to share.
- Caching services.
- Expensive objects intended to be reused.

## Important

A Singleton can be accessed concurrently by multiple HTTP requests.

If it contains mutable shared state, thread safety must be considered.

For example, a shared `List<Employee>` that multiple requests modify is not automatically thread-safe.

---

# 6. Comparison of All Three Lifetimes

| Behavior | Transient | Scoped | Singleton |
|---|---|---|---|
| New instance | Every resolution | Every scope | Once |
| Same within one request? | Not necessarily | Yes | Yes |
| Shared across requests? | No | No | Yes |
| Application-wide instance? | No | No | Yes |
| Typical example | Formatter | Repository | Cache |

### Easy way to remember

- **Transient:** New every time.
- **Scoped:** Same within one scope.
- **Singleton:** Same throughout application lifetime.

---

# 7. Practical Implementation — GUID Experiment

We implemented a service to identify whether two resolutions return the same object.

## 7.1 LifetimeDemoService.cs

```csharp
namespace EmployeeManagement.API.Services
{
    public class LifetimeDemoService
    {
        public Guid Id { get; } = Guid.NewGuid();
    }
}
```

Every newly constructed instance receives a new GUID.

The read-only property ensures that consumers cannot change the ID after construction.

## 7.2 Registration

We changed the registration in `Program.cs` to test each lifetime.

### Experiment A — Transient

```csharp
builder.Services.AddTransient<LifetimeDemoService>();
```

### Experiment B — Scoped

```csharp
builder.Services.AddScoped<LifetimeDemoService>();
```

### Experiment C — Singleton

```csharp
builder.Services.AddSingleton<LifetimeDemoService>();
```

Only one registration should be active at a time for this experiment.

## 7.3 LifetimeDemoController.cs

```csharp
using EmployeeManagement.API.Services;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeManagement.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class LifetimeDemoController : ControllerBase
    {
        private readonly LifetimeDemoService _service1;
        private readonly LifetimeDemoService _service2;

        public LifetimeDemoController(
            LifetimeDemoService service1,
            LifetimeDemoService service2)
        {
            _service1 = service1;
            _service2 = service2;
        }

        [HttpGet]
        public IActionResult Get()
        {
            return Ok(new
            {
                Instance1 = new { Id = _service1.Id },
                Instance2 = new { Id = _service2.Id },
                AreSame = ReferenceEquals(_service1, _service2)
            });
        }
    }
}
```

`ReferenceEquals()` checks whether both variables refer to the exact same object in memory.

It does not compare the values of their properties.

## 7.4 Testing the API

Endpoint:

```http
GET /api/LifetimeDemo
```

We called this endpoint multiple times and observed the IDs.

### Experiment A — Transient output

Request 1:

```json
{
    "instance1": {
        "id": "8193e687-f3fe-4f17-a96c-9cfe73567ca9"
    },
    "instance2": {
        "id": "0dd4e8ef-4aaf-401f-805c-16e5e4e51d12"
    },
    "areSame": false
}
```

Request 2:

```json
{
    "instance1": {
        "id": "4027d8d4-7305-4f8a-bf58-88c32cc6087f"
    },
    "instance2": {
        "id": "b602ad9a-5d74-405c-bdee-24c514f23d4b"
    },
    "areSame": false
}
```

**Observation:**

- Both injections within the same request have different IDs.
- New instances are created for subsequent requests.
- `ReferenceEquals()` returns false.

Conclusion: Transient creates a new instance every time it is resolved.

### Experiment B — Scoped output

Request 1:

```json
{
    "instance1": {
        "id": "2a83c607-71d0-4054-879c-8bc74a970545"
    },
    "instance2": {
        "id": "2a83c607-71d0-4054-879c-8bc74a970545"
    },
    "areSame": true
}
```

Request 2:

```json
{
    "instance1": {
        "id": "27b4a139-2624-42de-8b37-07f1a38dcb07"
    },
    "instance2": {
        "id": "27b4a139-2624-42de-8b37-07f1a38dcb07"
    },
    "areSame": true
}
```

**Observation:**

- Both injections within the same request have the same ID.
- The second request receives a different ID.
- `ReferenceEquals()` returns true within each request.

Conclusion: Scoped creates one instance per scope and reuses it within that scope.

### Experiment C — Singleton output

Request 1:

```json
{
    "instance1": {
        "id": "cd069c17-40e8-482e-a597-046f48da2ba0"
    },
    "instance2": {
        "id": "cd069c17-40e8-482e-a597-046f48da2ba0"
    },
    "areSame": true
}
```

Request 2:

```json
{
    "instance1": {
        "id": "cd069c17-40e8-482e-a597-046f48da2ba0"
    },
    "instance2": {
        "id": "cd069c17-40e8-482e-482e-a597-046f48da2ba0"
    },
    "areSame": true
}
```

**Observation:**

- Both injections have the same ID.
- The ID remains unchanged across separate requests.
- The same object is reused throughout the application's lifetime.

Conclusion: Singleton provides one shared instance.

Note: The experiment was initially labelled Transient in the test notes, but the observed output represents Singleton behavior. The registration in the committed code was `AddSingleton()`.

---

# 8. Important Concept — Singleton and Mutable Shared State

Consider this repository:

```csharp
public class EmployeeRepository
{
    private readonly List<Employee> _employees = new();
}
```

If registered as Singleton:

```csharp
builder.Services.AddSingleton<
    IEmployeeRepository,
    EmployeeRepository
>();
```

The repository and its list are shared across requests.

```text
Application
    |
    v
Singleton EmployeeRepository
    |
    v
One shared List<Employee>
    |
    +---- Request 1 reads/writes it
    |
    +---- Request 2 reads/writes it
    |
    +---- Request 3 reads/writes it
```

## What could go wrong?

Imagine two HTTP requests modifying the same list concurrently.

- Request 1 adds an employee.
- Request 2 also modifies the list.
- Both requests access the same shared object.

A normal `List<T>` is not thread-safe for concurrent modifications.

This can cause race conditions, exceptions, or unexpected results.

### Key takeaway

Singleton is not inherently unsafe.

The risk arises when multiple threads access shared mutable state without appropriate synchronization.

---

# 9. In-Memory Data vs Persistent Storage

During our exercise, we considered using Singleton for `EmployeeRepository` because we wanted employee data to remain available across HTTP requests.

Singleton appears to solve the problem:

```text
Request 1 → Add Employee
                  |
                  v
           Shared List<Employee>
                  |
                  v
Request 2 → Get Employees
                  |
                  v
           Employee returned
```

However, Singleton does not provide permanent data storage.

## What happens when the application stops?

```text
Application Running
       |
       v
Singleton Repository
       |
       v
In-memory List<Employee>
       |
       v
Application Stops
       |
       v
All in-memory objects are destroyed
       |
       v
Application Starts Again
       |
       v
New Singleton Repository
       |
       v
New Empty List<Employee>
```

Therefore:

- Singleton preserves data across requests while the application is running.
- It does not preserve data after application shutdown or restart.
- A new application process creates a new Singleton instance.

## Production design

For actual employee data, use persistent storage such as PostgreSQL or another database.

```text
EmployeeController
       |
       v
EmployeeService
       |
       v
EmployeeRepository
       |
       v
PostgreSQL Database
```

The database stores data independently of the application's object lifetime.

**Important:** Scoped repositories are generally appropriate for request-based database operations. Singleton should not be selected merely to preserve data across requests.

---

# 10. Selecting the Right Lifetime

| Requirement | Suitable lifetime | Reason |
|---|---|---|
| Lightweight formatter | Transient | New instance per resolution is acceptable |
| Request-based repository | Scoped | Shared within one request |
| EF Core DbContext | Scoped | Designed for a unit of work/request scope |
| Application-wide cache | Singleton | Shared across requests |
| Stateless shared service | Singleton or Transient | Depends on object cost and design |
| In-memory shared repository | Singleton technically preserves state across requests, but has concurrency and persistence limitations | Not a production persistence solution |

### Important consideration

A stateless service does not automatically need to be Transient.

A stateless service may be Transient, Scoped, or Singleton depending on its dependencies, thread safety, resource management and intended reuse.

---

# 11. Day 5 — Checkpoint Questions and Answers

### Q1. What is the difference between Transient and Scoped?

Transient creates a new instance every time the service is resolved.

Scoped creates one instance per scope and reuses it throughout that scope.

### Q2. If two controllers in the same HTTP request depend on the same Scoped service, will they receive the same instance?

Yes. Both controllers receive the same instance because they are resolved within the same request scope.

### Q3. If two separate HTTP requests resolve a Scoped service, will they receive the same instance?

No. Each HTTP request normally has its own scope, so each receives a different instance.

### Q4. Why does Singleton create only one instance?

Singleton is designed to provide one shared instance throughout the application's lifetime. It can be useful for services that are expensive to create or intended to be shared across requests.

The defining characteristic is its application-wide lifetime, not simply object creation cost.

### Q5. What could go wrong if a Singleton service contains a normal mutable List<Employee>?

Multiple HTTP requests may modify the same shared list concurrently.

Since a normal `List<T>` is not thread-safe for concurrent modifications, race conditions, exceptions or unexpected results may occur.

### Q6. Which lifetime would you choose for EmployeeRepository in our current project, and why?

Scoped is a suitable choice for our repository because it provides one instance per HTTP request.

Although Singleton would preserve the in-memory list across requests, it introduces shared mutable state and thread-safety concerns. It also does not provide durable persistence.

### Q7. Which lifetime would you choose for a stateless formatting service, and why?

Transient is a reasonable choice for a lightweight stateless formatting service because a new instance can be created for each resolution.

However, Singleton could also be appropriate if the service is safe to share and has no shorter-lived dependencies.

---

# 12. Common Mistakes

1. Thinking Scoped means one instance for the entire application.
2. Thinking Transient means one instance per HTTP request.
3. Thinking Singleton means permanent data storage.
4. Assuming a Singleton is automatically thread-safe.
5. Assuming every stateless service must be Transient.
6. Using Singleton merely to preserve in-memory data across requests.
7. Forgetting that each HTTP request normally has its own scope.
8. Assuming object creation cost alone determines the correct lifetime.

---

# 13. Day 5 — What / Why / How / When Summary

| Concept | What | Why | How |
|---|---|---|---|
| Transient | New instance per resolution | Avoid sharing instances | `AddTransient()` |
| Scoped | One instance per scope | Share within a request | `AddScoped()` |
| Singleton | One shared application instance | Reuse across requests | `AddSingleton()` |
| Scope | A boundary for scoped services | Manage instance reuse | ASP.NET Core creates request scopes |
| Thread safety | Safe access from multiple threads | Prevent concurrent access problems | Synchronization or thread-safe design |
| Persistent storage | Data survives application restarts | Retain business data | Database or durable storage |

---

# 14. Interview Quick Revision

**Q: What are the three DI lifetimes in ASP.NET Core?**

Transient, Scoped and Singleton.

**Q: What is the difference between Scoped and Singleton?**

Scoped creates one instance per scope, typically one per HTTP request. Singleton creates one instance for the application's lifetime.

**Q: Can a Singleton service be accessed by multiple requests simultaneously?**

Yes. Multiple requests can access the same Singleton instance concurrently.

**Q: Is Singleton thread-safe by default?**

No. Thread safety depends on the implementation.

**Q: Is DbContext registered as Singleton or Scoped by default?**

Scoped by default when registered using `AddDbContext()`.

**Q: Does Singleton preserve data after application restart?**

No. In-memory objects are destroyed when the application process stops.

**Q: Can a Transient service be injected into a Singleton?**

Yes, but the transient dependency may effectively remain alive as long as the Singleton retains it. This is one of the lifetime issues we'll explore in Day 6.

---

# 15. Day 5 Completion Checklist

- [x] Understand Transient.
- [x] Understand Scoped.
- [x] Understand Singleton.
- [x] Implement LifetimeDemoService.
- [x] Implement LifetimeDemoController.
- [x] Test multiple resolutions within one request.
- [x] Test multiple HTTP requests.
- [x] Compare GUID values.
- [x] Understand Singleton and shared mutable state.
- [x] Understand in-memory state versus persistent storage.
- [x] Answer checkpoint questions.
- [x] Review and commit coding changes.
- [ ] Save Day 5 learning notes.
- [ ] Commit and tag the notes in Git.

---

# 16. Pending Topics for Day 6

The next chapter will build on today's concepts:

1. Captive dependency.
2. Singleton depending on Scoped service.
3. Scope validation.
4. Creating and managing scopes manually.
5. Service disposal and `IDisposable`.
6. Thread-safety implications of shared services.

**Next Chapter: Day 6 — Captive Dependencies, Scope Management and Disposal.**

> Note that to the point use case of these are still not known very well as other concepts and practice is required for that. therefore **10. Selecting the Right Lifetime** is still not very well clear.