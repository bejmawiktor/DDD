# DDD

[![Build and test](https://github.com/bejmawiktor/DDD/actions/workflows/build-test.yml/badge.svg)](https://github.com/bejmawiktor/DDD/actions/workflows/build-test.yml)

A set of .NET (net10.0) libraries providing tactical Domain-Driven Design patterns: entities, aggregates, value objects, domain events, plus optional validation and operation-rules layers and ASP.NET Core / MediatR integrations.

Example usage: https://github.com/bejmawiktor/Identity

## Packages

| Package | Description |
|---|---|
| `DDD.Domain` | Core library: `Entity`, `AggregateRoot`, `ValueObject`, `Identifier`, `Enumeration`, the domain events mechanism (`EventManager`, `IEvent`), and repository interfaces (`IRepository`, `IAsyncRepository`). |
| `DDD.Domain.Model.Validation` | Extends `DDD.Domain` with validation support for entities and aggregates built on `Utils.Validation` (`DomainObjectValidator`, plus `AggregateRoot`/`Entity`/`ValueObject`/`Identifier` variants with an attached validator). |
| `DDD.Domain.Model.Rules` | Operation rules for entities and aggregates built on `Utils.Rules` (`DomainRulesEnforcer`, plus `AggregateRoot`/`Entity` variants with an attached rules enforcer, with or without a validator). |
| `DDD.Domain.Model.Validation.AspNetCore` | Integrates domain validation results with ASP.NET Core (converts validation errors/`Result` into MVC responses, carrying error metadata over as problem details extension members). |
| `DDD.Domain.Events.MediatR` | MediatR-based domain event dispatcher — publishes domain events as MediatR notifications. |
| `DDD.Domain.Events.AspNetCore` | `WebApplication` extension for configuring the `CompositeEventDispatcher` on ASP.NET Core startup. |
| `DDD.Application` | Application layer for hexagonal architecture: domain DTOs (`IDomainObjectDto`, `IAggregateRootDto`), DTO converters, and repository adapters (`IRepositoryAdapter`, `IAsyncRepositoryAdapter`). |

Each project is published as an independent NuGet package.

## Key concepts

### Domain model (`DDD.Domain`)

- **`Entity<TIdentifier>`** / **`AggregateRoot<TIdentifier>`** — objects with identity; equality is based solely on type and `Id`.
- **`ValueObject`** / **`ValueObject<TValue>`** — value objects with structural equality (based on `GetEqualityMembers`).
- **`Identifier<TIdentifierValue, TDerivedIdentifier>`** — strongly-typed identifiers built on top of `ValueObject`.
- **`Enumeration<TValue, TEnumeration>`** — typed enumerations with implicit conversion to/from their underlying value.
- **Domain events** — `Event`/`IEvent` represent an event; `EventManager` (a singleton, scoped via `EventsScope`) collects events and dispatches them through a configured `IEventDispatcher`/`ICompositeEventDispatcher`.
- **Repositories** — `IRepository<TAggregateRoot, TIdentifier>` and `IAsyncRepository<TAggregateRoot, TIdentifier>` define the contract for accessing aggregates.

### Validation (`DDD.Domain.Model.Validation`)

`AggregateRoot`/`Entity`/`ValueObject`/`Identifier` variants that take an extra `TValidator` generic parameter deriving from `DomainObjectValidator<TValidator, TTarget>`, letting you define validation rules for a domain object using `Utils.Validation`.

### Rules (`DDD.Domain.Model.Rules`)

A validator decides whether a *state* is valid; a rules enforcer decides whether an *operation* is allowed in the object's current state. `AggregateRoot`/`Entity` variants take a `TRulesEnforcer` generic parameter deriving from `DomainRulesEnforcer<TRulesEnforcer, TTarget>` — either next to `TValidator` (`AggregateRoot<TId, TSelf, TValidator, TRulesEnforcer>`) or on its own (`AggregateRoot<TId, TSelf, TRulesEnforcer>`). Inside the object the enforcer is the protected `RulesEnforcer`; outside it, construct the enforcer for the object and call `Check`.

### Domain events + MediatR/ASP.NET Core

`DDD.Domain.Events.MediatR` provides an `EventDispatcher` that publishes events as `EventNotification<TEvent>` through `IMediator`. `DDD.Domain.Events.AspNetCore` exposes `UseCompositeEventDispatcher` to register dispatchers on application startup, e.g.:

```csharp
app.UseCompositeEventDispatcher((config, services) =>
    config.WithMediatRDispatcher(services.GetRequiredService<IMediator>()));
```

### Application layer (`DDD.Application`)

Supports mapping domain aggregates/entities to DTOs (`IDomainObjectDto`, `IAggregateRootDto`, converters) and repository adapters that bridge domain repositories with DTO-based repositories — in line with hexagonal architecture. `IAsyncEventsUnitOfWork` (and its synchronous twin `IEventsUnitOfWork`) is the unit of work whose transactions take ownership of a `TransactionalEventsScope`.

## Usage examples

### Value objects

```csharp
using DDD.Domain.Model;

public class Email : ValueObject<string>
{
    public Email(string value) : base(value) { }

    protected override void ValidateValue(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || !value.Contains('@'))
            throw new ArgumentException("Invalid email address.", nameof(value));
    }
}

Email a = new("john@example.com");
Email b = new("john@example.com");

Console.WriteLine(a == b); // True — equality is structural
```

### Identifiers

```csharp
using DDD.Domain.Model;

public class CustomerId : Identifier<Guid, CustomerId>
{
    public CustomerId(Guid value) : base(value) { }

    protected override void ValidateValue(Guid value)
    {
        if (value == Guid.Empty)
            throw new ArgumentException("Customer id cannot be empty.", nameof(value));
    }
}
```

### Entities and aggregate roots

```csharp
using DDD.Domain.Model;

public class Customer : AggregateRoot<CustomerId>
{
    public Email Email { get; private set; }

    public Customer(CustomerId id, Email email) : base(id)
    {
        this.Email = email;
    }

    public void ChangeEmail(Email newEmail) => this.Email = newEmail;
}
```

Two `Customer` instances are equal when they share the same runtime type and `Id` — field values are irrelevant for identity comparison.

### Enumerations

```csharp
using DDD.Domain.Model;

public class OrderStatus : Enumeration<string, OrderStatus>
{
    public static readonly OrderStatus Pending = new(nameof(Pending));
    public static readonly OrderStatus Shipped = new(nameof(Shipped));
    public static readonly OrderStatus Cancelled = new(nameof(Cancelled));

    protected override string DefaultValue => nameof(Pending);

    public OrderStatus() { }

    private OrderStatus(string value) : base(value) { }
}

OrderStatus status = "Shipped"; // implicit conversion from the underlying value
string value = OrderStatus.Pending; // implicit conversion back to the underlying value
```

### Domain events

Raise events from inside your aggregates and dispatch them once a unit of work completes, using `EventManager` and `EventsScope` to batch dispatch until the scope is disposed/published:

```csharp
using DDD.Domain.Events;

public class CustomerRegistered : Event
{
    public CustomerId CustomerId { get; }

    public CustomerRegistered(CustomerId customerId) => this.CustomerId = customerId;
}

// Configure a dispatcher once at startup.
EventManager.Instance.Dispatcher = myEventDispatcher;

// Batch events raised within a unit of work and publish them together.
using (EventsScope scope = new())
{
    EventManager.Instance.Notify(new CustomerRegistered(customer.Id));
    // ... more domain work, more events ...

    scope.Publish(); // or `await scope.PublishAsync();`
}
```

Without an active `EventsScope`, `Notify`/`NotifyAsync` dispatch events immediately.

#### Storing events in the same transaction as the data

`EventsScope.PublishAsync()` hands events to the global dispatcher, so publishing
them after a commit can still lose them if the process stops in between. A
`TransactionalEventsScope` closes that gap: it buffers events the same way, but
releases them only to the dispatcher of the transaction it was created for — an
`IAsyncTransactionalEventDispatcher`, which stores each event in that transaction and
delivers it after the commit. Begin the transaction on a unit of work implementing
`IAsyncEventsUnitOfWork` (`DDD.Application.Persistence`), create the scope for that
transaction, and decide whether to publish — the scope does it:

```csharp
await using IAsyncEventsTransactionScope transactionScope =
    await unitOfWork.BeginTransactionAsync();

using TransactionalEventsScope eventsScope = new(transactionScope);

order.AddLine(line);
await unitOfWork.OrdersRepository.UpdateAsync(order);

await eventsScope.PublishAsync();
await transactionScope.CompleteAsync();
```

- Events published before `CompleteAsync` are committed with the data and delivered
  after the commit; a scope disposed without publishing drops them.
- Publishing after the transaction completed or rolled back throws
  `InvalidOperationException`.
- The scope can't exist without a transaction: its constructor takes one and binds to
  it through `IAsyncEventsTransactionScope.Attach`. Declared after the transaction, it
  is also disposed before it, so the two always nest correctly.
- The scope must be the outermost events scope; creating it inside another one
  throws `InvalidOperationException`.
- Disposing the transaction without completing it rolls back the data and the
  published events together.
- Delivery is at least once, so event handlers have to be idempotent.
- For a store that writes synchronously there are synchronous counterparts:
  `IEventsUnitOfWork.BeginTransaction()`, `IEventsTransactionScope`,
  `TransactionalEventsScope.Publish()` and `ISyncTransactionalEventDispatcher`. Don't
  implement them by blocking on an asynchronous store.
- `IAsyncEventsTransactionScope.Attach(...)` and
  `TransactionalEventsScope.AttachDispatcher(...)` are the handshake between the scope
  and a transaction implementation; code raising events never calls them.
- An implementation of `IAsyncEventsUnitOfWork` writes one `BeginTransactionAsync()`
  returning `IAsyncEventsTransactionScope`; the interface bridges the inherited
  `IAsyncUnitOfWork.BeginTransactionAsync()` to it.

### Repositories

```csharp
using DDD.Domain.Persistence;

public interface ICustomerRepository : IRepository<Customer, CustomerId> { }
```

### Domain validation (`DDD.Domain.Model.Validation`)

Define a validator describing the rules for an aggregate/entity/value object, then use it from the domain object through the inherited `Validator` property:

```csharp
using DDD.Domain.Model;
using DDD.Domain.Model.Validation;
using Utils.Functional;
using Utils.Validation;

public class CustomerValidator : DomainObjectValidator<CustomerValidator, Customer>
{
    public string? Name { get; set; }

    protected override CustomerValidator ValidationSource => this;

    public CustomerValidator()
    {
        this.Configuration.WithValidation(
            nameof(this.Name),
            source => string.IsNullOrWhiteSpace(source.Name)
                ? new ValidationError(nameof(this.Name), "Name is required.")
                : null
        );
    }

    protected override void UpdateSource(Customer validationTarget) =>
        this.Name = validationTarget.Name;
}

public class Customer : AggregateRoot<CustomerId, Customer, CustomerValidator>
{
    private string name;

    public string Name
    {
        get => this.name;
        set
        {
            this.Validator.Ensure(nameof(this.Name), source => source.Name = value);
            this.name = value;
        }
    }

    public Customer(CustomerId id, string name) : base(id)
    {
        this.name = name;
    }
}
```

`Ensure` (from `Utils.Validation`) validates and throws on failure — the same as `Validate(...).ThrowIfFailed()`.

### Operation rules (`DDD.Domain.Model.Rules`)

Describe each operation with a context record, implement one `Check` per context in an enforcer, and call `Ensure` from the domain object before it changes anything:

```csharp
using DDD.Domain.Model.Rules;
using Utils.Functional;
using Utils.Rules;
using Utils.Validation;

public static class OrderRules
{
    public record Modification;

    public record Cancellation(Guid CancelledBy);
}

public class OrderRulesEnforcer
    : DomainRulesEnforcer<OrderRulesEnforcer, Order>,
        IRuleEnforcer<OrderRules.Modification>,
        IRuleEnforcer<OrderRules.Cancellation>
{
    public static RuleError CancelledOrderError { get; } =
        new(nameof(Order.IsCancelled), "Order is already cancelled.");

    public static RuleError ForeignCancellationError { get; } =
        new(nameof(OrderRules.Cancellation.CancelledBy), "Only the customer can cancel the order.");

    public OrderRulesEnforcer() { }

    public OrderRulesEnforcer(Order order) : base(order) { }

    public RuleResult<IError> Check(OrderRules.Modification context) =>
        this.Target.IsCancelled
            ? RuleResult<IError>.Failed(CancelledOrderError)
            : RuleResult<IError>.Successful();

    public RuleResult<IError> Check(OrderRules.Cancellation context) =>
        RuleResult<IError>.Combine(
            this.Check(new OrderRules.Modification()),
            this.Target.CustomerId == context.CancelledBy
                ? RuleResult<IError>.Successful()
                : RuleResult<IError>.Failed(ForeignCancellationError));
}

public class Order : AggregateRoot<OrderId, Order, OrderRulesEnforcer>
{
    public Guid CustomerId { get; }
    public bool IsCancelled { get; private set; }

    public Order(OrderId id, Guid customerId) : base(id)
    {
        this.CustomerId = customerId;
    }

    public void Cancel(Guid cancelledBy)
    {
        this.RulesEnforcer.Ensure(new OrderRules.Cancellation(cancelledBy));

        this.IsCancelled = true;
    }
}
```

An application service asks before acting, so a refusal comes back as a result rather than an exception:

```csharp
RuleResult<IError> result = new OrderRulesEnforcer(order).Check(new OrderRules.Cancellation(userId));
```

Use `AggregateRoot<TId, TSelf, TValidator, TRulesEnforcer>` (and the matching `Entity`) when the object also has invariants of its own — it exposes `Validator` and `RulesEnforcer` side by side. Rule errors are `RuleError`s from `Utils.Rules`. `DDD.Domain.Model.Validation.AspNetCore` keys them by field exactly like validation errors, but answers `409 Conflict` when every error is a `RuleError` — the request was valid, the current state refused it.

The rule-only `AggregateRoot<TId, TSelf, TRulesEnforcer>` and `Entity<TId, TSelf, TRulesEnforcer>` have the same number of type parameters as the validator variants in `DDD.Domain.Model`, so a file importing both namespaces must qualify the base class (`DDD.Domain.Model.Rules.AggregateRoot<...>`).

### ASP.NET Core: converting validation results to responses (`DDD.Domain.Model.Validation.AspNetCore`)

```csharp
using DDD.Domain.Validation.AspNetCore;

[HttpPost]
public IActionResult Register(RegisterCustomerRequest request)
{
    IResult<Customer, IError> result = this.customerService.Register(request);

    return result.ToActionResult(this.HttpContext);
}
```

A failed result is converted into a `ProblemDetails` response with the matching HTTP status code; a successful result becomes `200 OK` (optionally with the returned value serialized as the body).

#### Attaching extra data to the response with error metadata

Any error can carry `Metadata` (`Utils.Functional.Error`) — a dictionary of extra machine-readable values. It is written to the response as RFC 7807 extension members:

```csharp
using Utils.Functional;
using Utils.Validation;

Error error = new(
    "Registration failed.",
    new Dictionary<string, object?>() { { "errorCode", "E-001" }, { "retryable", true } });

// metadata is available on every error type, so a field-specific
// validation error can carry it too
ValidationError validationError = new(
    "email",
    "Email is already taken.",
    new Dictionary<string, object?>() { { "errorCode", "E-002" } });
```

```json
{
  "detail": "Registration failed.",
  "status": 400,
  "errorCode": "E-001",
  "retryable": true,
  "traceId": "00-2f7c…"
}
```

Rules worth knowing:

- Aggregate errors are flattened before conversion, **including nested aggregates** — validation errors keep their field names in the `errors` dictionary and every error keeps its metadata, no matter how deeply it is nested.
- Errors that are all `RuleError`s yield `409 Conflict`; a lone `NotFoundError` yields `404`; anything else, including rule errors mixed with validation errors, yields `400`. Field keys come from any `IFieldError`, so validation and rule errors share the `errors` dictionary.
- When several errors claim the same metadata key, the values are collected into an **array**, in the order the errors appear.
- `traceId` always comes from the current `Activity`/`HttpContext`; metadata with that name cannot overwrite it.
- `AggregateError` is a container rather than a failure cause of its own and carries no metadata — the data lives on the aggregated errors.

### Dispatching domain events through MediatR (`DDD.Domain.Events.MediatR`)

```csharp
using DDD.Domain.Events.MediatR;

public class CustomerRegisteredHandler : IEventHandler<CustomerRegistered>
{
    public Task Handle(CustomerRegistered @event, CancellationToken cancellationToken)
    {
        // react to the event
        return Task.CompletedTask;
    }
}
```

### Wiring it up on ASP.NET Core startup (`DDD.Domain.Events.AspNetCore`)

```csharp
using DDD.Domain.Events.AspNetCore;
using DDD.Domain.Events.MediatR;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblyContaining<Program>());

var app = builder.Build();

app.UseCompositeEventDispatcher((config, services) =>
    config.WithMediatRDispatcher(services.GetRequiredService<IMediator>()));
```

### Application layer: DTOs, converters and repository adapters (`DDD.Application`)

```csharp
using DDD.Application.Model;
using DDD.Application.Model.Converters;
using DDD.Application.Persistence;
using DDD.Application.Persistence.Adapters;
using DDD.Domain.Persistence;

public class CustomerDto : IAggregateRootDto<Customer, CustomerId>
{
    public string Id { get; set; } = default!;
    public string Name { get; set; } = default!;

    public Customer ToDomainObject() => new(new CustomerId(Guid.Parse(this.Id)), this.Name);
}

public class CustomerDtoConverter
    : IAggregateRootDtoConverter<Customer, CustomerId, CustomerDto, string>
{
    public CustomerDto ToDto(Customer customer) =>
        new() { Id = customer.Id.Value.ToString(), Name = customer.Name };

    public string ToDtoIdentifier(CustomerId identifier) => identifier.Value.ToString();
}

public interface ICustomerDtoRepository : IDtoRepository<CustomerDto, string> { }

// Bridges a DTO-based repository (e.g. backed by EF Core, a REST client, etc.)
// with the domain-facing `IRepository<Customer, CustomerId>` contract.
public class CustomerRepository
    : IRepositoryAdapter<
        CustomerDto,
        string,
        ICustomerDtoRepository,
        CustomerDtoConverter,
        Customer,
        CustomerId
    >,
        ICustomerRepository
{
    ICustomerDtoRepository IRepositoryAdapter<
        CustomerDto, string, ICustomerDtoRepository, CustomerDtoConverter, Customer, CustomerId
    >.DtoRepository => this.DtoRepository;

    private ICustomerDtoRepository DtoRepository { get; }

    public CustomerRepository(ICustomerDtoRepository dtoRepository) =>
        this.DtoRepository = dtoRepository;
}
```

`CustomerRepository` now implements `IRepository<Customer, CustomerId>` (`Get`, `Add`, `Update`, `Remove`) purely by delegating to `ICustomerDtoRepository` through `CustomerDtoConverter` — no manual mapping code required in the adapter itself.

## Requirements

- .NET SDK 10.0
- The [Utils](https://github.com/bejmawiktor/Utils) package (v7.1.1 or later) for the domain, validation and rules modules

## Building and testing

```bash
dotnet restore DDD.slnx
dotnet build DDD.slnx
dotnet run --project tests/DDD.Tests
```

The tests use TUnit, which ships its own runner, so the suite runs as a program rather than through `dotnet test`.

Unit tests live in `tests/DDD.Tests`, with one directory per module.

## Installation

Packages are available on NuGet:

```bash
dotnet add package DDD.Domain
dotnet add package DDD.Domain.Model.Validation
dotnet add package DDD.Domain.Model.Validation.AspNetCore
dotnet add package DDD.Domain.Model.Rules
dotnet add package DDD.Domain.Events.MediatR
dotnet add package DDD.Domain.Events.AspNetCore
dotnet add package DDD.Application
```

## License

Author: Wiktor Bejma.
