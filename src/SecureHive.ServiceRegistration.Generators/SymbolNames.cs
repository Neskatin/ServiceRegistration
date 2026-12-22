using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace SecureHive.ServiceRegistration.Generators;

public sealed partial class ServiceRegistrationGenerator
{
    private static string GetExtensionName(string lifetime, bool keyed)
        => keyed ? $"AddKeyed{lifetime}" : $"Add{lifetime}";

    private static string GetAccessibility(INamedTypeSymbol symbol)
        => symbol.DeclaredAccessibility switch
        {
            Accessibility.Internal => "internal",
            Accessibility.Private => "private",
            _ => "public",
        };

    private static string EscapeString(string value)
        => value.Replace("\\", "\\\\").Replace("\"", "\\\"");

    private static string GetSafeHintName(INamedTypeSymbol symbol)
        => symbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)
            .Replace("global::", string.Empty)
            .Replace('.', '_')
            .Replace('<', '_')
            .Replace('>', '_')
            .Replace(',', '_')
            .Replace(' ', '_');

    private static string GetTypeDeclarationName(INamedTypeSymbol type)
    {
        if (type.TypeParameters.Length == 0)
        {
            return type.Name;
        }

        return type.Name + "<" + string.Join(", ", type.TypeParameters.Select(parameter => parameter.Name)) + ">";
    }

    private static ImmutableArray<string> GetConstructorParameterNames(ImmutableArray<InjectedProperty> properties)
    {
        var names = ImmutableArray.CreateBuilder<string>(properties.Length);
        var usedNames = new HashSet<string>(StringComparer.Ordinal);

        foreach (var property in properties)
        {
            var baseName = ToParameterName(property.Property.Name);
            var name = baseName;
            var suffix = 1;
            while (!usedNames.Add(name))
            {
                name = baseName + suffix;
                suffix++;
            }

            names.Add(EscapeIdentifier(name));
        }

        return names.ToImmutable();
    }

    private static string ToParameterName(string propertyName)
    {
        if (string.IsNullOrEmpty(propertyName))
        {
            return "value";
        }

        if (propertyName.Length == 1)
        {
            return propertyName.ToLowerInvariant();
        }

        return char.ToLowerInvariant(propertyName[0]) + propertyName.Substring(1);
    }

    private static string EscapeIdentifier(string identifier)
        => SyntaxFacts.GetKeywordKind(identifier) == SyntaxKind.None ? identifier : "@" + identifier;
}
