# Day 4 — ServiceDescriptor, Service Resolution & Multiple Implementations

## Learning Objectives

By the end of this chapter, you should understand:

1. What is `ServiceDescriptor`?
2. How does `IServiceCollection` maintain service registrations?
3. What information does a `ServiceDescriptor` contain?
4. Difference between `GetService()` and `GetRequiredService()`.
5. How the DI container handles multiple implementations of the same interface.
6. How to inject multiple implementations using `IEnumerable<T>`.
7. What happens when a required service is not registered.

---

# 1. What is ServiceDescriptor?

## What?

`ServiceDescriptor` represents metadata about a service registration.

It describes how a particular service should be provided by the DI container.

It is not the actual service object. It is a registration record.

## Why?

The DI container needs registration information to determine:

- Which service is requested.
- Which implementation should be used.
- What lifetime should be applied.

## How?

Consider:

```csharp
builder.Services.AddScoped<
    INotificationService,
    SmsNotificationService
>();
```

Conceptually, this creates a registration descriptor:

| Property | Value |
|---|---|
| ServiceType | `INotificationService` |
| ImplementationType | `SmsNotificationService` |
| Lifetime | Scoped |

### ServiceDescriptor properties

- `ServiceType`: The requested service type or abstraction.
- `ImplementationType`: The concrete implementation type, when registered using a type.
- `Lifetime`: The lifetime associated with the registration.

### Example: Same service and implementation type

Not every registration requires an interface and a separate implementation.

```csharp
builder.Services.AddScoped<EmployeeService>();
```

Here, both the service type and implementation type are `EmployeeService`.

Conceptually:

| Property | Value |
|---|---|
| ServiceType | `EmployeeService` |
| ImplementationType | `EmployeeService` |
| Lifetime | Scoped |

Compare this with:

```csharp
builder.Services.AddScoped<
    INotificationService,
    SmsNotificationService
>();
```

Here, the service type and implementation type are different.

**Important:** Both forms create service registrations. An interface-to-implementation mapping is not mandatory.

### Key takeaway

`ServiceDescriptor` = Metadata about a service registration, not the actual service instance.

---

# 2. Understanding IServiceCollection and ServiceDescriptor

We already learned that `builder.Services` represents `IServiceCollection`.

When we register services:

```csharp
builder.Services.AddScoped<
    IEmployeeRepository,
    EmployeeRepository
>();

builder.Services.AddScoped<EmployeeService>();
```

The collection maintains registration descriptors for these services.

Conceptually:

```text
IServiceCollection
       |
       +---- ServiceDescriptor
       |         |
       |         +---- ServiceType: IEmployeeRepository
       |         +---- ImplementationType: EmployeeRepository
       |         +---- Lifetime: Scoped
       |
       +---- ServiceDescriptor
                 |
                 +---- ServiceType: EmployeeService
                 +---- ImplementationType: EmployeeService
                 +---- Lifetime: Scoped
```

## Inspecting registrations

We can inspect registered descriptors using:

```csharp
foreach (var descriptor in builder.Services)
{
    Console.WriteLine(
        $"Service: {descriptor.ServiceType.Name}, " +
        $"Implementation: {descriptor.ImplementationType?.Name}, " +
        $"Lifetime: {descriptor.Lifetime}"
    );
}
```

Place this code after registrations and before:

```csharp
var app = builder.Build();
```

You will see registrations belonging to your application and ASP.NET Core framework.

Some registrations may use factories or instances, so `ImplementationType` can be null. Understanding why is a pending topic for Day 7.

---

# 3. GetService() vs GetRequiredService()

Both methods are used to resolve services through `IServiceProvider`.

## 3.1 GetService<T>()

```csharp
var service = app.Services.GetService<EmployeeService>();
```

Behavior:

- If the service is registered, an instance is returned.
- If the service is not registered, `null` is returned.

## 3.2 GetRequiredService<T>()

```csharp
var service = app.Services.GetRequiredService<EmployeeService>();
```

Behavior:

- If the service is registered, an instance is returned.
- If the service is not registered, an exception is thrown.

## Comparison

| Scenario | GetService<T>() | GetRequiredService<T>() |
|---|---|---|
| Service registered | Returns instance | Returns instance |
| Service not registered | Returns null | Throws exception |
| Typical use | Optional resolution | Required resolution |

## Practical example

Suppose we have:

```csharp
public interface IEmployeeLogger
{
    void Log(string message);
}
```

But we haven't registered its implementation.

Using:

```csharp
var logger = app.Services.GetService<IEmployeeLogger>();
```

The result is:

```csharp
logger == null
```

Whereas:

```csharp
var logger = app.Services.GetRequiredService<IEmployeeLogger>();
```

An exception is thrown because the service is not registered.

## Important: Constructor injection

Consider:

```csharp
public class EmployeeController : ControllerBase
{
    private readonly EmployeeService _employeeService;

    public EmployeeController(EmployeeService employeeService)
    {
        _employeeService = employeeService;
    }
}
```

`EmployeeService` is a required constructor dependency.

If the container cannot resolve it, controller activation fails.

ASP.NET Core's constructor dependency resolution enforces required dependencies by default. It does not silently pass null for a missing required dependency.

**Interview takeaway:** Constructor injection treats dependencies as required by default.

---

# 4. Multiple Implementations of the Same Interface

This is an important feature of the built-in DI container.

Suppose an application supports two notification methods:

- Email
- SMS

We can represent both using a common abstraction.

## 4.1 Interface

`INotificationService.cs`

```csharp
public interface INotificationService
{
    void Send(string message);
}
```

The interface defines the contract that all notification implementations must follow.

## 4.2 Email implementation

`EmailNotificationService.cs`

```csharp
public class EmailNotificationService : INotificationService
{
    public void Send(string message)
    {
        Console.WriteLine($"Email: {message}");
    }
}
```

## 4.3 SMS implementation

`SmsNotificationService.cs`

```csharp
public class SmsNotificationService : INotificationService
{
    public void Send(string message)
    {
        Console.WriteLine($"SMS: {message}");
    }
}
```

Both classes implement the same interface but provide different implementations.

Conceptually:

```text
          INotificationService
                  |
          +-------+-------+
          |               |
          v               v
 EmailNotification   SmsNotification
      Service             Service
```

---

# 5. Registering Multiple Implementations

We can register both implementations using `AddScoped()`.

```csharp
builder.Services.AddScoped<
    INotificationService,
    EmailNotificationService
>();

builder.Services.AddScoped<
    INotificationService,
    SmsNotificationService
>();
```

Now the DI container has two registrations for the same service type.

## What happens when we inject a single interface?

Consider:

```csharp
public class NotificationController : ControllerBase
{
    private readonly INotificationService _notificationService;

    public NotificationController(
        INotificationService notificationService)
    {
        _notificationService = notificationService;
    }
}
```

When the built-in DI container resolves a single `INotificationService`, it returns the **last registered implementation**.

In this example:

```text
INotificationService
        |
        +---- EmailNotificationService
        |
        +---- SmsNotificationService
                    |
                    v
             Single resolution
                    |
                    v
          SmsNotificationService
```

### Important rule

For multiple registrations of the same service type:

- Single service injection: Last registration wins.
- Collection injection: All registrations are provided.

This rule applies to the built-in Microsoft DI container.

---

# 6. Injecting All Implementations Using IEnumerable<T>

What if we need both email and SMS implementations?

We can use:

```csharp
IEnumerable<INotificationService>
```

## Example

```csharp
public class NotificationController : ControllerBase
{
    private readonly IEnumerable<INotificationService>
        _notificationServices;

    public NotificationController(
        IEnumerable<INotificationService> notificationServices)
    {
        _notificationServices = notificationServices;
    }
}
```

Now the container provides all registered implementations.

We can execute them using:

```csharp
foreach (var notificationService in _notificationServices)
{
    notificationService.Send("Employee created");
}
```

Expected output:

```text
Email: Employee created
SMS: Employee created
```

## Comparison

| Injection | Result |
|---|---|
| `INotificationService` | Last registered implementation |
| `IEnumerable<INotificationService>` | All registered implementations |

## Real-world use cases

Multiple implementations are useful when an application needs different ways to perform the same operation.

Examples:

1. **Notifications:** Email, SMS, push notifications.
2. **Payment providers:** Stripe, PayPal, Razorpay.
3. **File storage:** Local storage, Azure Blob Storage, Amazon S3.
4. **Report exporters:** PDF, Excel, CSV.
5. **Data providers:** Different database or external API implementations.

The common abstraction allows consumers to work with the contract instead of depending on a particular implementation.

---

# 7. Practical Implementation — Employee Management API

We added notification functionality to our existing project.

## Project structure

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
│   ├── EmployeeService.cs
│   ├── INotificationService.cs
│   ├── EmailNotificationService.cs
│   └── SmsNotificationService.cs
│
└── Program.cs
```

## Implementation tasks completed

1. Created `INotificationService`.
2. Created `EmailNotificationService`.
3. Created `SmsNotificationService`.
4. Registered both implementations in `Program.cs`.
5. Tested single-interface injection.
6. Tested `IEnumerable<INotificationService>` injection.
7. Inspected registered `ServiceDescriptor` objects.

The notification implementations use `Console.WriteLine()` to simulate sending notifications. No actual email or SMS integration is involved.

---

# 8. Practical Experiment — Removing a Required Registration

We performed an additional experiment to understand what happens when a required service is not registered.

Initially:

```csharp
builder.Services.AddScoped<EmployeeService>();
```

We temporarily removed this registration.

However, the controller still required:

```csharp
public EmployeeController(EmployeeService employeeService)
{
    _employeeService = employeeService;
}
```

When an API request tried to activate the controller, ASP.NET Core returned an error indicating that it could not resolve the service type `EmployeeService`.

## Why?

The resolution process was:

```text
HTTP Request
     |
     v
EmployeeController activation
     |
     v
Requires EmployeeService
     |
     v
DI Container checks registration
     |
     v
EmployeeService not registered
     |
     v
Dependency cannot be resolved
     |
     v
Controller activation fails
```

### Conclusion

If a required constructor dependency is not registered, the DI container cannot construct the consumer.

This demonstrates why correct service registration is important.

---

# 9. Important Concepts and Rules

| Concept | Key point |
|---|---|
| ServiceDescriptor | Metadata describing a service registration |
| ServiceType | Type requested from the container |
| ImplementationType | Concrete implementation type, when type-based registration is used |
| Lifetime | Defines how the service instance is reused |
| GetService<T>() | Returns null if unavailable |
| GetRequiredService<T>() | Throws if unavailable |
| Single interface injection | Last registration wins |
| IEnumerable<T> injection | Resolves all registered implementations |
| Missing required dependency | Resolution/activation fails |

---

# 10. Common Mistakes

1. Assuming `ServiceDescriptor` is the actual service object.
2. Assuming every registration requires a separate interface and implementation.
3. Confusing service registration with service resolution.
4. Assuming `GetService()` throws when a service is missing.
5. Assuming the first registered implementation wins during single-service injection.
6. Assuming a single interface injection provides all registered implementations.
7. Forgetting to use `IEnumerable<T>` when all implementations are required.
8. Forgetting to register a required constructor dependency.

---

# 11. Day 4 — What / Why / How / When Summary

| Concept | What | Why | How |
|---|---|---|---|
| ServiceDescriptor | Registration metadata | Describes how a service is provided | Created through service registration |
| GetService | Optional resolution | Dependency may not be available | `GetService<T>()` |
| GetRequiredService | Required resolution | Dependency must be available | `GetRequiredService<T>()` |
| Multiple registrations | Several implementations for one abstraction | Supports different behaviors | Multiple `AddScoped()` calls |
| IEnumerable<T> | Collection of implementations | Allows using all registered implementations | Constructor injection |
| Single interface injection | Resolves one implementation | When one implementation is required | Inject the interface directly |

---

# 12. Interview Questions and Answers

### Q1. What is ServiceDescriptor?

ServiceDescriptor is metadata representing a service registration. It contains information about the service type, implementation and lifetime.

### Q2. Is ServiceDescriptor the actual service object?

No. It represents registration metadata. The actual service instance is created when the service is resolved, according to its registration and lifetime.

### Q3. Does every service registration require an interface and implementation?

No. We can register a concrete class directly:

```csharp
builder.Services.AddScoped<EmployeeService>();
```

In this case, the service type and implementation type are both EmployeeService.

### Q4. What is the difference between GetService and GetRequiredService?

GetService returns null if the requested service is not registered. GetRequiredService throws an exception if it cannot resolve the service.

### Q5. What happens when multiple implementations of the same interface are registered?

When a single interface is injected, the last registered implementation is provided by the built-in DI container.

### Q6. How can we receive all registered implementations?

By injecting `IEnumerable<T>` of the required interface.

### Q7. What is the difference between INotificationService and IEnumerable<INotificationService>?

INotificationService resolves a single implementation, whereas IEnumerable<INotificationService> resolves all registered implementations.

### Q8. Give real-world examples of multiple implementations.

Email and SMS notifications, multiple payment providers, file storage providers and report exporters.

### Q9. What happens if a required service is not registered?

The DI container cannot resolve the dependency, so activation of the consuming class fails.

### Q10. Why would we use IEnumerable<T> in constructor injection?

It allows a class to receive and iterate over all registered implementations of an abstraction without depending on their concrete classes.

---

# 13. Day 4 — Final Takeaways

1. ServiceDescriptor represents service registration metadata.
2. A registration can use an abstraction and implementation or a concrete type directly.
3. GetService returns null when a service is unavailable.
4. GetRequiredService throws when a service is unavailable.
5. Constructor injection treats required dependencies as required by default.
6. Multiple implementations can be registered against the same interface.
7. Single-interface resolution returns the last registered implementation.
8. IEnumerable<T> provides all registered implementations.
9. Missing required registrations cause dependency resolution or activation failures.

---

# 14. Pending Topic — Revisit on Day 7

**Question: Why can ImplementationType be null?**

Deferred until we study advanced service registrations:

- Factory-based registration.
- Instance-based registration.
- Generic registrations.
- Conditional registrations.

Do not treat this as an unresolved Day 4 requirement. We will revisit it with practical examples on Day 7.

---
