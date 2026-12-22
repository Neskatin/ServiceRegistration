using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace SecureHive.ServiceRegistration.Generators;

[Generator]
public sealed partial class ServiceRegistrationGenerator : IIncrementalGenerator
{
    private const string AttributeRegistration = "SecureHive.ServiceRegistration.ServiceRegistrationAttribute";
    private const string AttributeModule = "SecureHive.ServiceRegistration.ServiceRegistrationModuleAttribute";
    private const string AttributeInject = "SecureHive.ServiceRegistration.InjectAttribute";

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var classes = context.SyntaxProvider
            .CreateSyntaxProvider(
                static (node, _) => node is ClassDeclarationSyntax,
                static (syntaxContext, _) => (ClassDeclarationSyntax)syntaxContext.Node)
            .Collect();

        context.RegisterSourceOutput(context.CompilationProvider.Combine(classes), static (sourceContext, value) => Execute(sourceContext, value.Left, value.Right));
    }

    private static void Execute(SourceProductionContext context, Compilation compilation, ImmutableArray<ClassDeclarationSyntax> classDeclarations)
    {
        var classes = classDeclarations
            .Select(node => compilation.GetSemanticModel(node.SyntaxTree).GetDeclaredSymbol(node))
            .Distinct(SymbolEqualityComparer.Default)
            .OfType<INamedTypeSymbol>()
            .Where(symbol => symbol.TypeKind == TypeKind.Class)
            .ToArray();

        var attributedServices = classes
            .SelectMany(GetAttributeRegistrations)
            .ToArray();

        if (attributedServices.Length > 0)
        {
            context.AddSource("SecureHive.ServiceRegistration.Generated.AttributedServiceRegistration.g.cs", SourceText.From(BuildAttributedRegistration(attributedServices), Encoding.UTF8));
        }

        foreach (var module in classes.SelectMany(GetModuleRegistrations).GroupBy(module => module.Module, SymbolEqualityComparer.Default))
        {
            var moduleType = (INamedTypeSymbol)module.Key!;
            context.AddSource($"{moduleType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat).Replace("global::", string.Empty).Replace('.', '_')}.ServiceRegistration.g.cs", SourceText.From(BuildModuleRegistration(moduleType, module.ToArray(), classes), Encoding.UTF8));
        }

        foreach (var constructorInjection in classes.Select(GetConstructorInjection).Where(injection => injection.ConstructorProperties.Length > 0))
        {
            context.AddSource($"{GetSafeHintName(constructorInjection.Type)}.ConstructorInjection.g.cs", SourceText.From(BuildConstructorInjection(constructorInjection), Encoding.UTF8));
        }
    }
}
