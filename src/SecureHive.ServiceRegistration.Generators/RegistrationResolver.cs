using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace SecureHive.ServiceRegistration.Generators;

public sealed partial class ServiceRegistrationGenerator
{
    private static bool Matches(INamedTypeSymbol candidate, ModuleRegistration registration)
    {
        if (candidate.IsAbstract || candidate.IsStatic || candidate.DeclaredAccessibility != Accessibility.Public)
        {
            return false;
        }

        if (SymbolEqualityComparer.Default.Equals(candidate, registration.Module))
        {
            return false;
        }

        if (registration.NamespaceStartsWith is not null &&
            !candidate.ContainingNamespace.ToDisplayString().StartsWith(registration.NamespaceStartsWith, StringComparison.Ordinal))
        {
            return false;
        }

        if (registration.NameStartsWith is not null && !candidate.Name.StartsWith(registration.NameStartsWith, StringComparison.Ordinal))
        {
            return false;
        }

        if (registration.NameEndsWith is not null && !candidate.Name.EndsWith(registration.NameEndsWith, StringComparison.Ordinal))
        {
            return false;
        }

        if (registration.NameContains is not null && candidate.Name.IndexOf(registration.NameContains, StringComparison.Ordinal) < 0)
        {
            return false;
        }

        if (registration.AssignableTo is not null && !IsAssignableTo(candidate, registration.AssignableTo))
        {
            return false;
        }

        if (registration.HasInterface is not null && !candidate.AllInterfaces.Any(@interface => SymbolEqualityComparer.Default.Equals(@interface, registration.HasInterface)))
        {
            return false;
        }

        return registration.RegistrationMethodName is not null || registration.AsSelf || registration.AsImplementedInterfaces || registration.AsSelfWithImplementedInterfaces;
    }

    private static ModuleMethodKey CreateModuleMethodKey(ModuleRegistration registration)
        => new(
            registration.MethodName,
            registration.ExtensionTargetType?.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            registration.RegistrationMethodName,
            registration.AsSelfWithImplementedInterfaces);

    private static CustomRegistrationInvocationKind GetCustomRegistrationInvocationKind(INamedTypeSymbol module, string registrationMethodName)
    {
        foreach (var method in module.GetMembers(registrationMethodName).OfType<IMethodSymbol>())
        {
            if (method.IsGenericMethod && method.TypeParameters.Length == 2 && method.Parameters.Length == 1)
            {
                return CustomRegistrationInvocationKind.GenericTypePair;
            }

            if (method is { IsGenericMethod: true, TypeParameters.Length: 1, Parameters.Length: 1 })
            {
                return CustomRegistrationInvocationKind.GenericTypeParameter;
            }
        }

        return CustomRegistrationInvocationKind.TypeArgument;
    }

    private static ImmutableArray<ServiceRegistration> ResolveServiceRegistrations(
        INamedTypeSymbol implementation,
        ImmutableArray<ITypeSymbol> explicitServiceTypes,
        bool asSelf,
        bool asImplementedInterfaces,
        bool asSelfWithImplementedInterfaces,
        string lifetime,
        string? name)
    {
        var builder = ImmutableArray.CreateBuilder<ServiceRegistration>();

        if (explicitServiceTypes.Length > 0)
        {
            // In shared-instance mode every service type except the implementation itself must forward to the self registration.
            builder.AddRange(explicitServiceTypes.Select(serviceType => new ServiceRegistration(
                implementation,
                serviceType,
                lifetime,
                name,
                resolveViaImplementation: asSelfWithImplementedInterfaces && !SymbolEqualityComparer.Default.Equals(serviceType, implementation))));
        }

        if (asImplementedInterfaces)
        {
            builder.AddRange(GetPublicImplementedInterfaces(implementation).Select(serviceType => new ServiceRegistration(implementation, serviceType, lifetime, name)));
        }

        if (asSelf)
        {
            builder.Add(new(implementation, implementation, lifetime, name));
        }

        if (asSelfWithImplementedInterfaces)
        {
            builder.Add(new(implementation, implementation, lifetime, name));
            builder.AddRange(GetPublicImplementedInterfaces(implementation).Select(serviceType => new ServiceRegistration(implementation, serviceType, lifetime, name, resolveViaImplementation: true)));
        }

        return [
            ..builder.ToImmutable()
                .Distinct(ServiceRegistrationComparer.Instance)
        ];
    }

    private static IEnumerable<ITypeSymbol> GetPublicImplementedInterfaces(INamedTypeSymbol implementation)
        => implementation.AllInterfaces.Where(@interface => @interface.DeclaredAccessibility == Accessibility.Public);

    private static bool IsAssignableTo(INamedTypeSymbol candidate, ITypeSymbol target)
    {
        if (SymbolEqualityComparer.Default.Equals(candidate, target))
        {
            return true;
        }

        for (var baseType = candidate.BaseType; baseType is not null; baseType = baseType.BaseType)
        {
            if (SymbolEqualityComparer.Default.Equals(baseType, target))
            {
                return true;
            }
        }

        return candidate.AllInterfaces.Any(@interface => SymbolEqualityComparer.Default.Equals(@interface, target));
    }
}
