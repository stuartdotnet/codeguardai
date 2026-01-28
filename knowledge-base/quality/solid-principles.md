# SOLID Principles for C# Development

Tags: clean-code, solid, design-principles, oop

## Overview
SOLID is an acronym for five design principles that make software designs more understandable, flexible, and maintainable.

## S - Single Responsibility Principle (SRP)

**Definition:** A class should have only one reason to change.

### Violation Example
```csharp
// ❌ BAD: Class has multiple responsibilities
public class UserService
{
    public void CreateUser(User user) { /* ... */ }
    public void SendWelcomeEmail(User user) { /* ... */ }
    public void LogUserActivity(User user) { /* ... */ }
    public void GenerateUserReport(User user) { /* ... */ }
}
```

### Correct Implementation
```csharp
// ✅ GOOD: Each class has single responsibility
public class UserRepository
{
    public void Create(User user) { /* ... */ }
}

public class EmailService
{
    public void SendWelcomeEmail(User user) { /* ... */ }
}

public class ActivityLogger
{
    public void LogActivity(User user, string activity) { /* ... */ }
}
```

## O - Open/Closed Principle (OCP)

**Definition:** Software entities should be open for extension but closed for modification.

### Violation Example
```csharp
// ❌ BAD: Requires modification to add new payment methods
public class PaymentProcessor
{
    public void ProcessPayment(Payment payment)
    {
        if (payment.Type == "CreditCard")
        {
            // Process credit card
        }
        else if (payment.Type == "PayPal")
        {
            // Process PayPal
        }
        // Adding new type requires modifying this class
    }
}
```

### Correct Implementation
```csharp
// ✅ GOOD: Can extend without modifying existing code
public interface IPaymentMethod
{
    void Process(Payment payment);
}

public class CreditCardPayment : IPaymentMethod
{
    public void Process(Payment payment) { /* ... */ }
}

public class PayPalPayment : IPaymentMethod
{
    public void Process(Payment payment) { /* ... */ }
}

public class PaymentProcessor
{
    public void ProcessPayment(Payment payment, IPaymentMethod method)
    {
        method.Process(payment);
    }
}
```

## L - Liskov Substitution Principle (LSP)

**Definition:** Derived classes must be substitutable for their base classes.

### Violation Example
```csharp
// ❌ BAD: Square changes behavior of Rectangle
public class Rectangle
{
    public virtual int Width { get; set; }
    public virtual int Height { get; set; }
    
    public int GetArea() => Width * Height;
}

public class Square : Rectangle
{
    public override int Width
    {
        get => base.Width;
        set { base.Width = value; base.Height = value; }
    }
    
    public override int Height
    {
        get => base.Height;
        set { base.Width = value; base.Height = value; }
    }
}
```

### Correct Implementation
```csharp
// ✅ GOOD: Use composition or separate abstractions
public interface IShape
{
    int GetArea();
}

public class Rectangle : IShape
{
    public int Width { get; set; }
    public int Height { get; set; }
    public int GetArea() => Width * Height;
}

public class Square : IShape
{
    public int Side { get; set; }
    public int GetArea() => Side * Side;
}
```

## I - Interface Segregation Principle (ISP)

**Definition:** Clients should not be forced to depend on interfaces they don't use.

### Violation Example
```csharp
// ❌ BAD: Fat interface forces implementation of unused methods
public interface IWorker
{
    void Work();
    void Eat();
    void Sleep();
}

public class Robot : IWorker
{
    public void Work() { /* ... */ }
    public void Eat() { throw new NotImplementedException(); } // Robots don't eat!
    public void Sleep() { throw new NotImplementedException(); } // Robots don't sleep!
}
```

### Correct Implementation
```csharp
// ✅ GOOD: Segregated interfaces
public interface IWorkable
{
    void Work();
}

public interface IFeedable
{
    void Eat();
}

public interface IRestable
{
    void Sleep();
}

public class Human : IWorkable, IFeedable, IRestable
{
    public void Work() { /* ... */ }
    public void Eat() { /* ... */ }
    public void Sleep() { /* ... */ }
}

public class Robot : IWorkable
{
    public void Work() { /* ... */ }
}
```

## D - Dependency Inversion Principle (DIP)

**Definition:** High-level modules should not depend on low-level modules. Both should depend on abstractions.

### Violation Example
```csharp
// ❌ BAD: High-level class depends on concrete implementation
public class OrderService
{
    private readonly SqlServerRepository _repository;
    
    public OrderService()
    {
        _repository = new SqlServerRepository(); // Tight coupling
    }
    
    public void SaveOrder(Order order)
    {
        _repository.Save(order);
    }
}
```

### Correct Implementation
```csharp
// ✅ GOOD: Depends on abstraction, uses dependency injection
public interface IRepository<T>
{
    void Save(T entity);
}

public class OrderService
{
    private readonly IRepository<Order> _repository;
    
    public OrderService(IRepository<Order> repository)
    {
        _repository = repository; // Injected dependency
    }
    
    public void SaveOrder(Order order)
    {
        _repository.Save(order);
    }
}
```

## Benefits of SOLID

1. **Maintainability:** Easier to understand and modify
2. **Testability:** Loosely coupled code is easier to unit test
3. **Flexibility:** Can adapt to changing requirements
4. **Reusability:** Well-designed components can be reused
5. **Scalability:** System grows without becoming unmanageable

## Common Code Smells Indicating SOLID Violations

- **God Classes:** Classes with too many responsibilities (SRP)
- **Switch Statements:** Type checking and branching (OCP)
- **NotImplementedException:** Interface segregation issues (ISP)
- **new Keyword:** Direct instantiation instead of DI (DIP)
- **Fragile Base Class:** LSP violations in inheritance

## References
- Robert C. Martin (Uncle Bob) - Agile Software Development: Principles, Patterns, and Practices
- Clean Architecture by Robert C. Martin