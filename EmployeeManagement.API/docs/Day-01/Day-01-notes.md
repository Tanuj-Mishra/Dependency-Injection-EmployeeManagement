# Day 1 — Understanding Coupling and Dependencies

## 1. Learning objectives

By the end of Day 1, I should understand:

- What dependencies are.
- What coupling means.
- Difference between tight coupling and loose coupling.
- Why directly creating dependent objects using `new` can cause tight coupling.
- Difference between abstraction and concrete implementation.
- Why using an interface alone does not mean Dependency Injection has been implemented.

---

## 2. What is a dependency?

A dependency exists when one class requires another class to perform its functionality.

Example:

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

Here:

- `EmployeeService` requires `EmployeeRepository`.
- Therefore, `EmployeeRepository` is a dependency of `EmployeeService`.


## 3. What is coupling?

**Coupling is the degree of dependency between two classes or components.**

### Types of coupling

| Tight coupling | Loose coupling |
|---|---|
| Strong dependency on a specific implementation. | Dependency is based on an abstraction or contract. |
| Changes in one component can require changes in another. | Implementations can be replaced more easily. |
| Less flexible. | More flexible. |
| Harder to isolate for testing. | Easier to isolate for testing. |

## 4. Understanding tight coupling in our project

Our current application has the following dependency structure:

```text
EmployeeController
       |
       | new EmployeeService()
       v
EmployeeService
       |
       | new EmployeeRepository()
       v
EmployeeRepository
       |
       v
In-memory Employee List
```

### A. Controller depends on Service

```csharp
public class EmployeeController : ControllerBase
{
    public IActionResult GetAllEmployees()
    {
        var service = new EmployeeService();

        return Ok(service.GetAllEmployees());
    }
}
```

Problem:

- The controller directly creates `EmployeeService`.
- It knows the concrete class it needs.
- It is responsible for object creation.
- Replacing the service implementation requires modifying the controller.

* Same goes for: `EmployeeService` on `EmployeeRepository`

## 5. What is an abstraction?

An abstraction defines a contract: what functionality is available, without specifying the internal implementation.

An interface is one way to define an abstraction in C#.

Example:

```csharp
public interface IEmployeeRepository
{
    void AddEmployee(Employee employee);

    List<Employee> GetAll();

    Employee? GetById(int id);
}
```


## 6. What is a concrete implementation?

A concrete implementation provides the actual behaviour defined by an abstraction.

Example:

```csharp
public class EmployeeRepository : IEmployeeRepository
{
    // Actual implementation of the interface methods.
}
```

Comparison:

| Abstraction | Concrete implementation |
|---|---|
| Defines a contract. | Implements the contract. |
| Describes what functionality is available. | Defines how functionality works. |
| Example: `IEmployeeRepository` | Example: `EmployeeRepository` |

## 7. Does using an interface automatically mean Dependency Injection?

No.

Consider this implementation:

```csharp
public class EmployeeService
{
    private readonly IEmployeeRepository _repository;

    public EmployeeService()
    {
        _repository = new EmployeeRepository();
    }
}
```

We have introduced an abstraction because the field uses `IEmployeeRepository`. However, we have not achieved Dependency Injection. Because `EmployeeService` is still responsible for creating the dependency:

```csharp
_repository = new EmployeeRepository();
```

### Important distinction

**Programming against an abstraction:**

The consumer depends on an interface rather than a concrete implementation.

**Dependency Injection:**

The consumer receives its dependency from an external source instead of creating it itself.

Therefore:

- An interface helps achieve loose coupling.
- Dependency Injection helps separate object creation from object usage.
- They are related concepts, but they are not the same thing.

## 8. Understanding the disappearing employee problem

Our current repository stores employees in an in-memory list:

```csharp
private readonly List<Employee> _employees = new();
```

Consider this sequence:

**Request 1 — POST**

```text
Controller creates EmployeeService A
        |
        v
Service A creates Repository A
        |
        v
Repository A creates List A
        |
        v
Employee is added to List A
```

**Request 2 — GET**

```text
Controller creates EmployeeService B
        |
        v
Service B creates Repository B
        |
        v
Repository B creates List B
        |
        v
List B is empty
```

The employee appears to disappear because the second request creates a completely new repository with a new empty list.

This demonstrates an important concept:

**Object creation and object lifetime affect application behaviour and state.**

We will explore object lifetimes in a later part of the DI learning plan.

## 9. Day 1 key takeaways

1. A dependency is another component that a class needs to perform its work.
2. Coupling describes the degree of dependency between components.
3. Tight coupling makes components harder to replace, test, and maintain independently.
4. Abstraction defines a contract.
5. Concrete implementation provides the actual behaviour.
6. Using an interface does not automatically implement Dependency Injection.
7. Creating dependencies using `new` inside a consumer means that consumer controls object creation.
8. Object creation and lifetime can affect application state.

## 10. Interview questions

**Q1. What is coupling?**

Coupling is the degree of dependency between classes or components.

**Q2. What is tight coupling?**

Tight coupling occurs when one component is strongly dependent on a specific implementation of another component.

**Q3. What is loose coupling?**

Loose coupling occurs when components depend on abstractions or contracts rather than specific implementations, making them easier to replace and test.

**Q4. What is an abstraction?**

An abstraction defines a contract that specifies what functionality a component should provide without exposing its implementation details.

**Q5. Does using an interface mean we have implemented Dependency Injection?**

No. An interface introduces an abstraction, but Dependency Injection also requires that the dependency be supplied from outside rather than created by the consuming class.

**Q6. Why is creating dependencies using `new` problematic?**

It makes the consuming class responsible for object creation and ties it to a concrete implementation.

---

## 11. Day 1 practical checkpoint

At the end of Day 1, the application intentionally has:

- An `Employee` model.
- An `EmployeeRepository` with an in-memory list.
- An `EmployeeService` that directly creates its repository.
- An `EmployeeController` that directly creates its service.
- Tight coupling between these components.
- A fresh repository instance for each request.

**Important:** These are intentional design limitations in our Day 1 implementation. Do not fix them in the Day 1 snapshot. They provide the baseline against which we will compare subsequent improvements.