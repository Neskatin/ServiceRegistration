# SecureHive.ServiceRegistration

[![PR Validation](https://github.com/Neskatin/ServiceRegistration/actions/workflows/pr.yml/badge.svg)](https://github.com/Neskatin/ServiceRegistration/actions/workflows/pr.yml)
[![Nightly](https://github.com/Neskatin/ServiceRegistration/actions/workflows/nightly.yml/badge.svg)](https://github.com/Neskatin/ServiceRegistration/actions/workflows/nightly.yml)
[![Deployment](https://github.com/Neskatin/ServiceRegistration/actions/workflows/deployment.yml/badge.svg)](https://github.com/Neskatin/ServiceRegistration/actions/workflows/deployment.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

Compile-time service registration for Microsoft.Extensions.DependencyInjection.

The package provides attributes and a source generator that emits static `IServiceCollection` methods. It supports explicit attribute registration and convention-based partial classes that scan the current project by type assignability, implemented interface, namespace, and class name.

## Installation

The packages are published to GitHub Packages. Add the source once, using a personal access token with the `read:packages` scope:

```bash
dotnet nuget add source https://nuget.pkg.github.com/Neskatin/index.json -n GitHub -u <github-user> -p <token> --store-password-in-clear-text
```

Install the generator package in the project that should receive generated registrations:

```bash
dotnet add package SecureHive.ServiceRegistration.Generators --version 1.0.0
```

The generator package references `SecureHive.ServiceRegistration`, which contains the attributes used in application code.

## Explicit Attribute Registration

```csharp
using Microsoft.Extensions.DependencyInjection;
using SecureHive.ServiceRegistration;

[ServiceRegistration(ServiceLifetime.Singleton, AsImplementedInterfaces = true)]
public sealed class SystemClock : IClock
{
    public DateTimeOffset Now => DateTimeOffset.UtcNow;
}
```

The generator emits:

```csharp
using SecureHive.ServiceRegistration.Generated;

services.AddServiceRegistrations();
```

If no service type mode is specified, `[ServiceRegistration]` registers the class as its implemented public interfaces. You can also use `ServiceTypes`, `AsSelf`, `AsImplementedInterfaces`, or `AsSelfWithImplementedInterfaces` to control the generated mappings.

## Convention Registration

```csharp
using Microsoft.Extensions.DependencyInjection;
using SecureHive.ServiceRegistration;

[ServiceRegistrationModule(
    ServiceLifetime.Scoped,
    MethodName = "AddApplicationServices",
    NameEndsWith = "Service",
    AsImplementedInterfaces = true)]
public static partial class ServiceRegistration;
```

The generator emits `AddApplicationServices(this IServiceCollection services)` in your partial class.

Convention modules match public, non-abstract, non-static classes in the current project. Available filters include `AssignableTo`, `HasInterface`, `NamespaceStartsWith`, `NameStartsWith`, `NameEndsWith`, and `NameContains`.

## Keyed or Named Services

```csharp
[ServiceRegistration(ServiceLifetime.Singleton, ServiceTypes = [typeof(IPaymentProvider)], Name = "paypal")]
public sealed class PaypalPaymentProvider : IPaymentProvider;
```

Named registrations emit .NET keyed DI calls such as `AddKeyedSingleton`.

## Constructor Injection

Mark properties with `[Inject]` on a `partial` class to generate a constructor that initializes them:

```csharp
using SecureHive.ServiceRegistration;

public sealed partial class OrderService
{
    [Inject]
    public IClock Clock { get; }
}
```

The generator emits a constructor equivalent to:

```csharp
public OrderService(IClock clock)
{
    Clock = clock;
}
```

Pass a type to resolve a different compatible class or interface than the property type:

```csharp
public sealed partial class OrderService
{
    [Inject(typeof(SystemClock))]
    public IClock Clock { get; }
}
```

This emits a constructor parameter of `SystemClock` and assigns it to the `IClock` property.

Injected properties must be declared on `partial` classes. Injected properties on partial base classes are passed through generated base constructors.

## Sample

Run the sample minimal API:

```bash
dotnet run --project samples/SecureHive.ServiceRegistration.Sample/SecureHive.ServiceRegistration.Sample.csproj
```

The sample also shows one-class-per-endpoint minimal API registration:

```csharp
[ServiceRegistrationModule(
    ServiceLifetime.Singleton,
    MethodName = "MapMinimalApiEndpoints",
    HasInterface = typeof(IEndpoint),
    NameEndsWith = "Endpoint",
    AsImplementedInterfaces = false,
    ExtensionTargetType = typeof(IEndpointRouteBuilder),
    RegistrationMethodName = nameof(MapEndpoint))]
public static partial class ServiceRegistration
{
    private static void MapEndpoint<TEndpoint>(IEndpointRouteBuilder app)
        where TEndpoint : IEndpoint
    {
        TEndpoint.MapEndpoint(app);
    }
}
```

The generator emits `MapMinimalApiEndpoints(this IEndpointRouteBuilder app)` and calls `MapEndpoint<YourEndpoint>(app)` for every matching endpoint type. Type-based callbacks such as `MapEndpoint(app, typeof(YourEndpoint))` are also supported. Endpoint classes do not have to be registered in the service container.

## Development

Requires the .NET SDK pinned in `global.json`. Run all checks (build, test, lint, license) with:

```bash
make check
```

See [CONTRIBUTING.md](CONTRIBUTING.md) and [CHANGELOG.md](CHANGELOG.md).

## License

This project is licensed under the [MIT License](LICENSE).
