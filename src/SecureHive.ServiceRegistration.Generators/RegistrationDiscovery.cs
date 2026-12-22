using Microsoft.CodeAnalysis;

namespace SecureHive.ServiceRegistration.Generators;

public sealed partial class ServiceRegistrationGenerator
{
    private static IEnumerable<ServiceRegistration> GetAttributeRegistrations(INamedTypeSymbol implementation)
    {
        foreach (var attribute in implementation.GetAttributes().Where(IsServiceRegistrationAttribute))
        {
            var lifetime = ReadLifetime(attribute);
            var serviceTypes = ReadTypeArray(attribute, "ServiceTypes");
            var asSelf = ReadBool(attribute, "AsSelf");
            var asImplementedInterfaces = ReadBool(attribute, "AsImplementedInterfaces");
            var asSelfWithImplementedInterfaces = ReadBool(attribute, "AsSelfWithImplementedInterfaces");
            var name = ReadString(attribute, "Name");

            if (asSelfWithImplementedInterfaces)
            {
                asSelf = false;
                asImplementedInterfaces = false;
            }

            if (!asSelf && !asImplementedInterfaces && !asSelfWithImplementedInterfaces && serviceTypes.Length == 0)
            {
                asImplementedInterfaces = true;
            }

            foreach (var serviceRegistration in ResolveServiceRegistrations(implementation, serviceTypes, asSelf, asImplementedInterfaces, asSelfWithImplementedInterfaces, lifetime, name))
            {
                yield return serviceRegistration;
            }
        }
    }

    private static IEnumerable<ModuleRegistration> GetModuleRegistrations(INamedTypeSymbol module)
    {
        foreach (var attribute in module.GetAttributes().Where(IsModuleAttribute))
        {
            var asSelfWithImplementedInterfaces = ReadBool(attribute, "AsSelfWithImplementedInterfaces");
            var asSelf = !asSelfWithImplementedInterfaces && ReadBool(attribute, "AsSelf");
            var asImplementedInterfaces = !asSelfWithImplementedInterfaces && ReadBool(attribute, "AsImplementedInterfaces", defaultValue: true);

            yield return new(
                module,
                ReadLifetime(attribute),
                ReadString(attribute, "MethodName") ?? "AddServices",
                ReadType(attribute, "AssignableTo"),
                ReadType(attribute, "HasInterface"),
                ReadString(attribute, "NamespaceStartsWith"),
                ReadString(attribute, "NameStartsWith"),
                ReadString(attribute, "NameEndsWith"),
                ReadString(attribute, "NameContains"),
                asSelf,
                asImplementedInterfaces,
                asSelfWithImplementedInterfaces,
                ReadString(attribute, "Name"),
                ReadType(attribute, "ExtensionTargetType"),
                ReadString(attribute, "RegistrationMethodName"));
        }
    }

    private static ConstructorInjection GetConstructorInjection(INamedTypeSymbol type)
        => new(
            type,
            [.. GetInjectedProperties(GetBaseTypes(type).Reverse())],
            [.. GetInjectedProperties([type])]);

    private static IEnumerable<INamedTypeSymbol> GetBaseTypes(INamedTypeSymbol type)
    {
        for (var baseType = type.BaseType; baseType is not null && baseType.SpecialType != SpecialType.System_Object; baseType = baseType.BaseType)
        {
            yield return baseType;
        }
    }

    private static IEnumerable<InjectedProperty> GetInjectedProperties(IEnumerable<INamedTypeSymbol> types)
        => types.SelectMany(type => type.GetMembers()
                .OfType<IPropertySymbol>()
                .Select(property => new
                {
                    Property = property,
                    Attribute = property.GetAttributes().FirstOrDefault(IsInjectAttribute),
                })
                .Where(injection =>
                    injection.Attribute is not null &&
                    !injection.Property.IsStatic &&
                    injection.Property.Parameters.Length == 0)
                .Select(injection => new InjectedProperty(injection.Property, ReadConstructorType(injection.Attribute!) ?? injection.Property.Type)));
}
