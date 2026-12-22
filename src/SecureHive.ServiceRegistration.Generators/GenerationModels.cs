using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace SecureHive.ServiceRegistration.Generators;

public sealed partial class ServiceRegistrationGenerator
{
    private sealed class ConstructorInjection
    {
        public ConstructorInjection(INamedTypeSymbol type, ImmutableArray<InjectedProperty> baseProperties, ImmutableArray<InjectedProperty> properties)
        {
            Type = type;
            BaseProperties = baseProperties;
            Properties = properties;
            ConstructorProperties = baseProperties.AddRange(properties);
        }

        public INamedTypeSymbol Type { get; }

        public ImmutableArray<InjectedProperty> BaseProperties { get; }

        public ImmutableArray<InjectedProperty> Properties { get; }

        public ImmutableArray<InjectedProperty> ConstructorProperties { get; }
    }

    private sealed class InjectedProperty
    {
        public InjectedProperty(IPropertySymbol property, ITypeSymbol constructorType)
        {
            Property = property;
            ConstructorType = constructorType;
        }

        public IPropertySymbol Property { get; }

        public ITypeSymbol ConstructorType { get; }
    }

    private sealed class ServiceRegistration
    {
        public ServiceRegistration(ITypeSymbol implementationType, ITypeSymbol serviceType, string lifetime, string? name, bool resolveViaImplementation = false)
        {
            ImplementationType = implementationType;
            ServiceType = serviceType;
            Lifetime = lifetime;
            Name = name;
            ResolveViaImplementation = resolveViaImplementation;
        }

        public ITypeSymbol ImplementationType { get; }

        public ITypeSymbol ServiceType { get; }

        public string Lifetime { get; }

        public string? Name { get; }

        public bool ResolveViaImplementation { get; }
    }

    private sealed class ModuleRegistration
    {
        public ModuleRegistration(
            INamedTypeSymbol module,
            string lifetime,
            string methodName,
            ITypeSymbol? assignableTo,
            ITypeSymbol? hasInterface,
            string? namespaceStartsWith,
            string? nameStartsWith,
            string? nameEndsWith,
            string? nameContains,
            bool asSelf,
            bool asImplementedInterfaces,
            bool asSelfWithImplementedInterfaces,
            string? name,
            ITypeSymbol? extensionTargetType,
            string? registrationMethodName)
        {
            Module = module;
            Lifetime = lifetime;
            MethodName = methodName;
            AssignableTo = assignableTo;
            HasInterface = hasInterface;
            NamespaceStartsWith = namespaceStartsWith;
            NameStartsWith = nameStartsWith;
            NameEndsWith = nameEndsWith;
            NameContains = nameContains;
            AsSelf = asSelf;
            AsImplementedInterfaces = asImplementedInterfaces;
            AsSelfWithImplementedInterfaces = asSelfWithImplementedInterfaces;
            Name = name;
            ExtensionTargetType = extensionTargetType;
            RegistrationMethodName = registrationMethodName;
        }

        public INamedTypeSymbol Module { get; }

        public string Lifetime { get; }

        public string MethodName { get; }

        public ITypeSymbol? AssignableTo { get; }

        public ITypeSymbol? HasInterface { get; }

        public string? NamespaceStartsWith { get; }

        public string? NameStartsWith { get; }

        public string? NameEndsWith { get; }

        public string? NameContains { get; }

        public bool AsSelf { get; }

        public bool AsImplementedInterfaces { get; }

        public bool AsSelfWithImplementedInterfaces { get; }

        public string? Name { get; }

        public ITypeSymbol? ExtensionTargetType { get; }

        public string? RegistrationMethodName { get; }
    }

    private sealed class ModuleMethodKey : IEquatable<ModuleMethodKey>
    {
        public ModuleMethodKey(string methodName, string? extensionTargetType, string? registrationMethodName, bool asSelfWithImplementedInterfaces)
        {
            MethodName = methodName;
            ExtensionTargetType = extensionTargetType;
            RegistrationMethodName = registrationMethodName;
            AsSelfWithImplementedInterfaces = asSelfWithImplementedInterfaces;
        }

        public string MethodName { get; }

        public string? ExtensionTargetType { get; }

        public string? RegistrationMethodName { get; }

        public bool AsSelfWithImplementedInterfaces { get; }

        public bool Equals(ModuleMethodKey? other)
            => other is not null &&
               MethodName == other.MethodName &&
               ExtensionTargetType == other.ExtensionTargetType &&
               RegistrationMethodName == other.RegistrationMethodName &&
               AsSelfWithImplementedInterfaces == other.AsSelfWithImplementedInterfaces;

        public override bool Equals(object? obj)
            => Equals(obj as ModuleMethodKey);

        public override int GetHashCode()
        {
            unchecked
            {
                var hash = MethodName.GetHashCode();
                hash = (hash * 397) ^ (ExtensionTargetType?.GetHashCode() ?? 0);
                hash = (hash * 397) ^ (RegistrationMethodName?.GetHashCode() ?? 0);
                hash = (hash * 397) ^ AsSelfWithImplementedInterfaces.GetHashCode();
                return hash;
            }
        }
    }

    private enum CustomRegistrationInvocationKind
    {
        TypeArgument,
        GenericTypeParameter,
        GenericTypePair,
    }

    private sealed class ServiceRegistrationComparer : IEqualityComparer<ServiceRegistration>
    {
        public static readonly ServiceRegistrationComparer Instance = new();

        public bool Equals(ServiceRegistration? x, ServiceRegistration? y)
            => x is not null &&
               y is not null &&
               SymbolEqualityComparer.Default.Equals(x.ImplementationType, y.ImplementationType) &&
               SymbolEqualityComparer.Default.Equals(x.ServiceType, y.ServiceType) &&
               x.Lifetime == y.Lifetime &&
               x.Name == y.Name &&
               x.ResolveViaImplementation == y.ResolveViaImplementation;

        public int GetHashCode(ServiceRegistration obj)
        {
            unchecked
            {
                var hash = SymbolEqualityComparer.Default.GetHashCode(obj.ImplementationType);
                hash = (hash * 397) ^ SymbolEqualityComparer.Default.GetHashCode(obj.ServiceType);
                hash = (hash * 397) ^ obj.Lifetime.GetHashCode();
                hash = (hash * 397) ^ (obj.Name?.GetHashCode() ?? 0);
                hash = (hash * 397) ^ obj.ResolveViaImplementation.GetHashCode();
                return hash;
            }
        }
    }
}
