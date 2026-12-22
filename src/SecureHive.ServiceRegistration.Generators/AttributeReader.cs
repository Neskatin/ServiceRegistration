using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace SecureHive.ServiceRegistration.Generators;

public sealed partial class ServiceRegistrationGenerator
{
    private static bool IsServiceRegistrationAttribute(AttributeData attribute)
        => attribute.AttributeClass?.ToDisplayString() == AttributeRegistration;

    private static bool IsModuleAttribute(AttributeData attribute)
        => attribute.AttributeClass?.ToDisplayString() == AttributeModule;

    private static bool IsInjectAttribute(AttributeData attribute)
        => attribute.AttributeClass?.ToDisplayString() == AttributeInject;

    private static string ReadLifetime(AttributeData attribute)
    {
        var value = attribute.ConstructorArguments.Length == 0 ? 2 : Convert.ToInt32(attribute.ConstructorArguments[0].Value);
        return value switch
        {
            0 => "Singleton",
            1 => "Scoped",
            _ => "Transient",
        };
    }

    private static ImmutableArray<ITypeSymbol> ReadTypeArray(AttributeData attribute, string name)
    {
        foreach (var argument in attribute.NamedArguments)
        {
            if (argument.Key == name && argument.Value.Kind == TypedConstantKind.Array)
            {
                return [
                    ..argument.Value.Values
                        .Select(value => value.Value)
                        .OfType<ITypeSymbol>()
                ];
            }
        }

        return ImmutableArray<ITypeSymbol>.Empty;
    }

    private static ITypeSymbol? ReadType(AttributeData attribute, string name)
    {
        foreach (var argument in attribute.NamedArguments)
        {
            if (argument.Key == name)
            {
                return argument.Value.Value as ITypeSymbol;
            }
        }

        return null;
    }

    private static ITypeSymbol? ReadConstructorType(AttributeData attribute)
    {
        if (attribute.ConstructorArguments.Length > 0)
        {
            return attribute.ConstructorArguments[0].Value as ITypeSymbol;
        }

        return ReadType(attribute, "Type");
    }

    private static string? ReadString(AttributeData attribute, string name)
    {
        foreach (var argument in attribute.NamedArguments)
        {
            if (argument.Key == name)
            {
                return argument.Value.Value as string;
            }
        }

        return null;
    }

    private static bool ReadBool(AttributeData attribute, string name, bool defaultValue = false)
    {
        foreach (var argument in attribute.NamedArguments)
        {
            if (argument.Key == name)
            {
                return argument.Value.Value is bool value ? value : defaultValue;
            }
        }

        return defaultValue;
    }
}
