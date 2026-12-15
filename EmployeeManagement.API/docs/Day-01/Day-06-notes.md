# Day 6 — Captive Dependencies, Scope Management & Disposal

## 1. Learning Objectives

By the end of this day, understand:

- What is a captive dependency?
- Why should a Singleton not directly depend on a Scoped service?
- How does scope validation work?
- How and when to create a DI scope manually?
- How does the DI container manage object disposal?
- Why are Singleton services not automatically thread-safe?
- Why can a Transient dependency captured by a Singleton have a lifetime issue?
- Why should factory-based service resolution be handled carefully?

---

## 2. Captive Dependency

### What is a Captive Dependency?

A captive dependency occurs when a service captures another service with a shorter lifetime and retains it beyond its intended lifetime.

In simple words:

A longer-lived service holds a shorter-lived dependency for longer than it should.

### Example: Singleton depending on Scoped

Consider two services.

**RequestContextService.cs**

```csharp
namespace EmployeeManagement.API.Services
{
    public class RequestContextService
    {
        public Guid InstanceId { get; } = Guid.NewGuid();
    }
}
```

**ApplicationService.cs**

```csharp
namespace EmployeeManagement.API.Services
{
    public class ApplicationService
    {
        private readonly RequestContextService _requestContext;

        public ApplicationService(RequestContextService requestContext)
        {
            _requestContext = requestContext;
        }

        public Guid GetRequestContextId()
        {
            return _requestContext.InstanceId;
        }
    }
}
```

Registration:

```csharp
builder.Services.AddScoped<RequestContextService>();
builder.Services.AddSingleton<ApplicationService>();
```

### What happens?

- `ApplicationService` is Singleton.
- `RequestContextService` is Scoped.
- The Singleton is created once and retains the Scoped dependency it receives.
- That Scoped dependency can consequently remain associated with the Singleton for the application's lifetime.

This violates the intended lifetime of the Scoped service.

### Real-world example

Imagine a `UserContextService` that stores information about the currently logged-in user.

If a Singleton captures it:

1. User A makes a request.
2. The Singleton retains the user context.
3. User B makes another request.
4. The Singleton may still use the previously captured context.

This can result in incorrect request-specific information being reused across requests.

**Important:** This example illustrates why request-specific data should not be stored in a Singleton.

---

## 3. Service Lifetime Compatibility

| Service consuming dependency | Dependency lifetime | Assessment |
|---|---|---|
| Singleton | Singleton | Generally safe |
| Singleton | Scoped | Invalid captive dependency |
| Singleton | Transient | May capture and retain the Transient instance |
| Scoped | Singleton | Generally safe |
| Scoped | Scoped | Safe within the same scope |
| Scoped | Transient | Generally safe |
| Transient | Singleton | Generally safe |
| Transient | Scoped | Safe when resolved within an appropriate scope |
| Transient | Transient | Generally safe |

### Important distinction

A Transient dependency injected into a Singleton is not automatically an error.

However, the Singleton retains the particular Transient instance supplied during its construction.

Therefore, that instance effectively remains available for the Singleton's lifetime.

If the Transient service contains state that was intended to be short-lived, this can cause problems.

---

## 4. Scope Validation

### What is Scope Validation?

Scope validation is an in-built mechanism of the .NET DI container that checks for invalid service lifetime resolution patterns.

It helps detect problems such as:

- Injecting a Scoped service into a Singleton.
- Resolving a Scoped service directly from the root provider.

### Enable Scope Validation

In `Program.cs`, before `builder.Build()`:

```csharp
builder.Host.UseDefaultServiceProvider(options =>
{
    options.ValidateScopes = true;
    options.ValidateOnBuild = true;
});
```

### ValidateScopes

Checks whether Scoped services are being resolved from an invalid scope, such as:

- Directly from the root service provider.
- Through a Singleton's dependency graph.

### ValidateOnBuild

Validates registered services when the service provider is built, wherever validation is possible.

### Example error

```text
Cannot consume scoped service
'RequestContextService'
from singleton
'ApplicationService'.
```

This is the expected error when the Singleton directly depends on the Scoped service.

**Important limitation:** Validation cannot detect every possible lifetime or thread-safety issue. In particular, dependencies resolved dynamically through factory delegates may hide relationships that cannot be inspected through constructor metadata alone.

---

## 5. Correcting a Captive Dependency

Change the registration:

```csharp
builder.Services.AddScoped<RequestContextService>();
builder.Services.AddScoped<ApplicationService>();
```

Now both services have the same lifetime.

The `ApplicationService` instance and its `RequestContextService` dependency are created and reused within the same scope.

This is appropriate when the application service itself requires request-specific context.

---

## 6. Manual Scope Creation — CreateScope()

### Why do we need CreateScope()?

Normally, ASP.NET Core creates a scope for each HTTP request.

However, some application operations execute outside an HTTP request.

Examples:

- Background services
- Scheduled jobs
- Queue consumers
- Batch processing
- Hosted services

These operations may need to resolve Scoped services.

We can create a scope manually using `CreateScope()`.

### Example

```csharp
using (var scope = app.Services.CreateScope())
{
    var service = scope.ServiceProvider
        .GetRequiredService<RequestContextService>();

    Console.WriteLine(service.InstanceId);
}
```

### What happens?

1. A new scope is created.
2. A Scoped service is resolved from that scope.
3. The service instance belongs to that scope.
4. When the `using` block ends, the scope is disposed.
5. Scoped disposable services owned by that scope are disposed.

### Experiment: Two independent scopes

```csharp
using (var scope1 = app.Services.CreateScope())
{
    var service1 = scope1.ServiceProvider
        .GetRequiredService<RequestContextService>();

    Console.WriteLine($"Scope 1: {service1.InstanceId}");
}

using (var scope2 = app.Services.CreateScope())
{
    var service2 = scope2.ServiceProvider
        .GetRequiredService<RequestContextService>();

    Console.WriteLine($"Scope 2: {service2.InstanceId}");
}
```

Expected result:

```text
Scope 1: 53a8e612-46ae-4e6c-bcac-979e7facf605
Scope 2: c19d129d-d4dd-453f-b4e6-c3790365e017
```

The actual GUIDs will differ.

**Conclusion:** Each scope gets its own Scoped service instance.

### Real-world example: Background processing

Suppose a background worker processes employee records from a queue.

The worker is typically Singleton, but `EmployeeRepository` or `DbContext` is Scoped.

The worker should create a scope for each processing operation and resolve the repository from that scope.

A common approach is to inject `IServiceScopeFactory` into the background worker and create scopes when needed.

Do not directly inject a Scoped repository into a Singleton background worker.

---

## 7. Object Disposal — IDisposable

### What is Disposal?

Some objects hold unmanaged resources or resources that need explicit cleanup.

Examples:

- Database connections
- File handles
- Network resources
- Streams

The `IDisposable` interface provides a standard cleanup mechanism through its `Dispose()` method.

### Example

**DisposableDemoService.cs**

```csharp
namespace EmployeeManagement.API.Services
{
    public class DisposableDemoService : IDisposable
    {
        public Guid InstanceId { get; } = Guid.NewGuid();

        public void Dispose()
        {
            Console.WriteLine($"Disposed: {InstanceId}");
        }
    }
}
```

Registration:

```csharp
builder.Services.AddScoped<DisposableDemoService>();
```

When a controller resolves this service through constructor injection, the DI container tracks the instance.

When the HTTP request scope ends, the container calls its `Dispose()` method.

### Service disposal based on lifetime

| Lifetime | When is the service disposed? |
|---|---|
| Transient | When the owning scope or root provider that tracks it is disposed |
| Scoped | When its owning scope is disposed |
| Singleton | When the root service provider/application is disposed |

### Who is responsible for disposal?

When the DI container creates and tracks a disposable service, it manages its disposal.

If you manually create an object using `new`, you are generally responsible for disposing it.

Example:

```csharp
using (var stream = new FileStream("data.txt", FileMode.Open))
{
    // Use stream
}
```

The `using` statement ensures that `Dispose()` is called.

**Important:** Do not manually dispose a service that the DI container owns while the container still expects to use it.

---

## 8. Singleton and Thread Safety

### What is Thread Safety?

Thread safety means that an object behaves correctly when multiple threads access it concurrently.

A Singleton instance is shared across the application.

Therefore, multiple requests may access the same instance at the same time.

### Example: EmployeeCounterService

```csharp
public class EmployeeCounterService
{
    public int Count { get; private set; }

    public void Increment()
    {
        Count++;
    }
}
```

Registration:

```csharp
builder.Services.AddSingleton<EmployeeCounterService>();
```

### Why can this be problematic?

Consider two requests executing `Count++` simultaneously.

The increment operation involves reading the current value, adding one, and writing the result.

These steps are not guaranteed to execute atomically.

Consequently, concurrent increments can cause lost updates.

### Safer implementation using Interlocked

```csharp
using System.Threading;

public class EmployeeCounterService
{
    private int _count;

    public int Count => Volatile.Read(ref _count);

    public void Increment()
    {
        Interlocked.Increment(ref _count);
    }
}
```

`Interlocked.Increment()` makes the increment operation atomic.

**Important:** Using `Interlocked` here makes the counter operation safe. It does not automatically make every operation in the Singleton thread-safe.

### Key takeaway

Singleton means one shared instance, not automatic thread safety.

---

## 9. Factory Resolution — Introduction

Factory-based registration is an alternative way to tell the DI container how to create a service.

### Normal type-based registration

```csharp
builder.Services.AddScoped<
    INotificationService,
    EmailNotificationService>();
```

The container knows the implementation type and constructs it.

### Factory-based registration

```csharp
builder.Services.AddScoped<INotificationService>(
    serviceProvider =>
    {
        var logger = serviceProvider
            .GetRequiredService<
                ILogger<EmailNotificationService>>();

        return new EmailNotificationService(logger);
    });
```

Here, a factory delegate describes how to create the service.

The `serviceProvider` parameter allows the factory to resolve other registered dependencies.

### Why use factories?

Factories can be useful when:

- Object creation requires custom logic.
- An implementation depends on configuration.
- The implementation must be selected conditionally.
- Construction requires additional steps.

### Factory registration vs Factory Design Pattern

| Concept | Meaning |
|---|---|
| DI factory registration | A delegate tells the DI container how to construct a registered service. |
| Factory Design Pattern | A design pattern that encapsulates object creation or implementation selection. |

These concepts are related but not identical.

Factory registration, instance registration, generic registration, and conditional registration are covered in Day 7. Factory Design Pattern is covered later.

---

## 10. Practical Exercises and Results

### Task 1 — Captive Dependency

**Objective:** Observe what happens when a Singleton depends on a Scoped service.

Registration:

```csharp
builder.Services.AddScoped<RequestContextService>();
builder.Services.AddSingleton<ApplicationService>();
```

**Observed result:**

```text
Cannot consume scoped service
'RequestContextService'
from singleton
'ApplicationService'.
```

**Conclusion:** The DI container correctly detected the invalid lifetime relationship.

### Task 2 — Correct the Lifetime

Change `ApplicationService` to Scoped:

```csharp
builder.Services.AddScoped<RequestContextService>();
builder.Services.AddScoped<ApplicationService>();
```

**Observed result:** Application started and worked correctly.

**Conclusion:** Both services now share the same scope.

### Task 3 — Create Two Independent Scopes

Create two scopes and resolve `RequestContextService` separately.

**Observed result:** Different GUIDs were printed for Scope 1 and Scope 2.

**Conclusion:** Each scope receives a separate Scoped instance.

### Task 4 — Verify Disposal

Create a service implementing `IDisposable`, register it as Scoped, and resolve it through a request.

**Observed result:** The service ID was printed in the console when `Dispose()` was called.

**Conclusion:** The DI container disposed of the Scoped service when its owning scope ended.

---

## 11. Important Interview Questions and Answers

**Q1. What is a captive dependency?**

A captive dependency occurs when a longer-lived service captures a shorter-lived dependency and retains it beyond its intended lifetime.

**Q2. Why is Singleton depending directly on Scoped problematic?**

A Singleton lives throughout the application lifetime, whereas a Scoped service is intended to live within a particular scope. The Singleton may retain request-specific state across multiple requests.

**Q3. What is scope validation?**

Scope validation is a DI container mechanism that detects invalid lifetime resolution patterns, such as resolving Scoped services from the root provider or injecting them into a Singleton.

**Q4. Why do we use CreateScope()?**

We use `CreateScope()` when we need an independent DI scope outside the normal HTTP request pipeline, such as in background jobs or queue consumers.

**Q5. What happens when a scope is disposed?**

The scope disposes the disposable services it owns. Those service instances should no longer be used.

**Q6. Who disposes DI-created services?**

The DI container manages the disposal of disposable services it creates and tracks.

**Q7. When are Scoped and Singleton services disposed?**

Scoped services are disposed when their owning scope ends. Singleton services are disposed when the root service provider/application shuts down.

**Q8. Why is a Singleton not automatically thread-safe?**

Because multiple threads can access the same Singleton instance concurrently. Shared mutable state requires appropriate synchronization.

**Q9. Why can a Transient dependency injected into a Singleton have a lifetime problem?**

The Singleton retains the particular Transient instance supplied during its construction. That instance is therefore retained for the Singleton's lifetime.

**Q10. Give a real-world example where manually creating a scope is necessary.**

A background worker processing queued employee records may need a Scoped repository or DbContext. It creates a scope using `IServiceScopeFactory`, resolves the repository, processes the records, and disposes the scope.

---

## 12. Day 6 Quick Revision

| Concept | Remember |
|---|---|
| Captive dependency | Longer-lived service retains shorter-lived dependency |
| Singleton → Scoped | Invalid direct dependency relationship |
| Singleton → Transient | Transient instance can be retained by Singleton |
| ValidateScopes | Detects invalid scope resolution |
| ValidateOnBuild | Validates service registrations during provider construction, where possible |
| CreateScope() | Creates a new independent DI scope |
| IDisposable | Provides explicit cleanup through Dispose() |
| Scoped disposal | When the owning scope ends |
| Singleton disposal | When root provider/application shuts down |
| Thread safety | Correct behaviour under concurrent access |
| Interlocked | Provides atomic operations |
| Factory registration | Delegate defines how DI creates a service |

---

## 13. Day 6 Completion Checklist

- [x] Understand captive dependencies.
- [x] Observe Singleton → Scoped validation failure.
- [x] Fix the dependency lifetime.
- [x] Create independent DI scopes.
- [x] Verify Scoped service disposal.
- [x] Understand Singleton thread-safety concerns.
- [x] Understand Transient capture by Singleton.
- [x] Learn the basic concept of factory resolution.

### Git checkpoint

After saving these notes:

```powershell
git status
git add .
git commit -m "Day 6: Understand captive dependencies and scope management"
git tag day-6
```

**Next: Day 7 — Advanced Service Registrations**

Topics:
1. Factory-based registration.
2. Instance-based registration.
3. Open generic registrations.
4. Conditional registration.
5. Understanding why `ServiceDescriptor.ImplementationType` can be null.
