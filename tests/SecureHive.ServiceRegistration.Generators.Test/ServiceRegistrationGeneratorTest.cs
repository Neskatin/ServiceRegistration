using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace SecureHive.ServiceRegistration.Generators.Test;

public sealed class ServiceRegistrationGeneratorTest
{
    [Fact]
    public void Initialize_AttributedAndConventionServices_GeneratesRegistrations()
    {
        // Arrange
        const string Source = """
            using Microsoft.Extensions.DependencyInjection;
            using SecureHive.ServiceRegistration;

            namespace Demo;

            [ServiceRegistrationModule(ServiceLifetime.Scoped, MethodName = "AddApplicationServices", NameEndsWith = "Service", AsImplementedInterfaces = true)]
            [ServiceRegistrationModule(ServiceLifetime.Singleton, MethodName = "AddNamedProviders", HasInterface = typeof(IPaymentProvider), NameContains = "Stripe", Name = "stripe")]
            public static partial class Registrations;

            public interface IEmailService { }
            public sealed class EmailService : IEmailService { }

            public interface IPaymentProvider { }
            public sealed class StripePaymentProvider : IPaymentProvider { }

            public interface IClock { }

            [ServiceRegistration(ServiceLifetime.Singleton, ServiceTypes = new[] { typeof(IClock) })]
            public sealed class SystemClock : IClock { }
            """;

        var compilation = CSharpCompilation.Create(
            "Demo",
            [CSharpSyntaxTree.ParseText(Source, CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Preview), cancellationToken: TestContext.Current.CancellationToken)],
            GetReferences(),
            new(OutputKind.DynamicallyLinkedLibrary));

        // Act
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new ServiceRegistrationGenerator());
        driver = driver.RunGenerators(compilation, TestContext.Current.CancellationToken);

        var generated = string.Join("\n", driver.GetRunResult().GeneratedTrees.Select(tree => tree.GetText().ToString()));

        // Assert
        Assert.Contains("AddServiceRegistrations", generated);
        Assert.Contains("services.AddSingleton<global::Demo.IClock, global::Demo.SystemClock>();", generated);
        Assert.Contains("AddApplicationServices", generated);
        Assert.Contains("services.AddScoped<global::Demo.IEmailService, global::Demo.EmailService>();", generated);
        Assert.Contains("AddNamedProviders", generated);
        Assert.Contains("        }\n\n        public static global::Microsoft.Extensions.DependencyInjection.IServiceCollection AddNamedProviders", generated);
        Assert.Contains("services.AddKeyedSingleton<global::Demo.IPaymentProvider, global::Demo.StripePaymentProvider>(\"stripe\");", generated);
    }

    [Fact]
    public void Initialize_NoImplicitUsings_GeneratesCompilableRegistrations()
    {
        // Arrange
        const string Source = """
            using Microsoft.Extensions.DependencyInjection;
            using SecureHive.ServiceRegistration;

            namespace Demo;

            [ServiceRegistrationModule(ServiceLifetime.Scoped, MethodName = "AddApplicationServices", NameEndsWith = "Service", AsImplementedInterfaces = true)]
            [ServiceRegistrationModule(ServiceLifetime.Singleton, MethodName = "AddWorkers", NameEndsWith = "Worker", AsSelfWithImplementedInterfaces = true)]
            public static partial class Registrations;

            public interface IEmailService { }
            public sealed class EmailService : IEmailService { }

            public interface IWorker { }
            public sealed class CompositeWorker : IWorker { }

            public interface IClock { }

            [ServiceRegistration(ServiceLifetime.Singleton, AsSelfWithImplementedInterfaces = true, Name = "system")]
            public sealed class SystemClock : IClock { }
            """;

        var parseOptions = CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Preview);
        var compilation = CSharpCompilation.Create(
            "Demo",
            [CSharpSyntaxTree.ParseText(Source, parseOptions, cancellationToken: TestContext.Current.CancellationToken)],
            GetReferences(),
            new(OutputKind.DynamicallyLinkedLibrary));

        // Act
        GeneratorDriver driver = CSharpGeneratorDriver.Create([new ServiceRegistrationGenerator().AsSourceGenerator()], parseOptions: parseOptions);
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out var diagnostics, TestContext.Current.CancellationToken);

        // Assert
        Assert.Empty(diagnostics);
        Assert.Equal(2, driver.GetRunResult().GeneratedTrees.Length);
        Assert.Empty(outputCompilation.GetDiagnostics(TestContext.Current.CancellationToken).Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error));
    }

    [Fact]
    public void Initialize_ModuleWithTypeCallback_GeneratesCallbackInvocations()
    {
        // Arrange
        const string Source = """
            using Microsoft.Extensions.DependencyInjection;
            using SecureHive.ServiceRegistration;

            namespace Demo;

            [ServiceRegistrationModule(
                ServiceLifetime.Singleton,
                MethodName = "MapEndpoints",
                HasInterface = typeof(IEndpoint),
                NameEndsWith = "Endpoint",
                AsImplementedInterfaces = false,
                ExtensionTargetType = typeof(IEndpointBuilder),
                RegistrationMethodName = nameof(MapEndpoint))]
            public static partial class Registrations
            {
                private static void MapEndpoint(IEndpointBuilder builder, System.Type endpointType)
                {
                }
            }

            public interface IEndpointBuilder { }

            public interface IEndpoint { }

            public sealed class HealthEndpoint : IEndpoint { }
            """;

        var compilation = CSharpCompilation.Create(
            "Demo",
            [CSharpSyntaxTree.ParseText(Source, CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Preview), cancellationToken: TestContext.Current.CancellationToken)],
            GetReferences(),
            new(OutputKind.DynamicallyLinkedLibrary));

        // Act
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new ServiceRegistrationGenerator());
        driver = driver.RunGenerators(compilation, TestContext.Current.CancellationToken);

        var generated = string.Join("\n", driver.GetRunResult().GeneratedTrees.Select(tree => tree.GetText().ToString()));

        // Assert
        Assert.Contains("public static global::Demo.IEndpointBuilder MapEndpoints(this global::Demo.IEndpointBuilder target)", generated);
        Assert.Contains("MapEndpoint(target, typeof(global::Demo.HealthEndpoint));", generated);
        Assert.DoesNotContain("AddSingleton<global::Demo.IEndpoint", generated);
    }

    [Fact]
    public void Initialize_ModuleWithGenericCallback_GeneratesGenericCallbackInvocations()
    {
        // Arrange
        const string Source = """
            using Microsoft.Extensions.DependencyInjection;
            using SecureHive.ServiceRegistration;

            namespace Demo;

            [ServiceRegistrationModule(
                ServiceLifetime.Singleton,
                MethodName = "MapEndpoints",
                HasInterface = typeof(IEndpoint),
                NameEndsWith = "Endpoint",
                AsImplementedInterfaces = false,
                ExtensionTargetType = typeof(IEndpointBuilder),
                RegistrationMethodName = nameof(MapEndpoint))]
            public static partial class Registrations
            {
                private static void MapEndpoint<TEndpoint>(IEndpointBuilder builder)
                    where TEndpoint : IEndpoint
                {
                }
            }

            public interface IEndpointBuilder { }

            public interface IEndpoint { }

            public sealed class HealthEndpoint : IEndpoint { }
            """;

        var compilation = CSharpCompilation.Create(
            "Demo",
            [CSharpSyntaxTree.ParseText(Source, CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Preview), cancellationToken: TestContext.Current.CancellationToken)],
            GetReferences(),
            new(OutputKind.DynamicallyLinkedLibrary));

        // Act
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new ServiceRegistrationGenerator());
        driver = driver.RunGenerators(compilation, TestContext.Current.CancellationToken);

        var generated = string.Join("\n", driver.GetRunResult().GeneratedTrees.Select(tree => tree.GetText().ToString()));

        // Assert
        Assert.Contains("public static global::Demo.IEndpointBuilder MapEndpoints(this global::Demo.IEndpointBuilder target)", generated);
        Assert.Contains("MapEndpoint<global::Demo.HealthEndpoint>(target);", generated);
        Assert.DoesNotContain("MapEndpoint(target, typeof(global::Demo.HealthEndpoint));", generated);
        Assert.DoesNotContain("AddSingleton<global::Demo.IEndpoint", generated);
    }

    [Fact]
    public void Initialize_ModuleAsSelfWithImplementedInterfaces_GeneratesForwardingRegistrations()
    {
        // Arrange
        const string Source = """
            using Microsoft.Extensions.DependencyInjection;
            using SecureHive.ServiceRegistration;

            namespace Demo;

            [ServiceRegistrationModule(
                ServiceLifetime.Singleton,
                MethodName = "AddWorkers",
                NameEndsWith = "Worker",
                AsSelfWithImplementedInterfaces = true)]
            public static partial class Registrations;

            public interface IFooWorker { }
            public interface IBarWorker { }

            public sealed class CompositeWorker : IFooWorker, IBarWorker { }
            """;

        var compilation = CSharpCompilation.Create(
            "Demo",
            [CSharpSyntaxTree.ParseText(Source, CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Preview), cancellationToken: TestContext.Current.CancellationToken)],
            GetReferences(),
            new(OutputKind.DynamicallyLinkedLibrary));

        // Act
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new ServiceRegistrationGenerator());
        driver = driver.RunGenerators(compilation, TestContext.Current.CancellationToken);

        var generated = string.Join("\n", driver.GetRunResult().GeneratedTrees.Select(tree => tree.GetText().ToString()));

        // Assert
        Assert.Contains("services.AddSingleton<global::Demo.CompositeWorker, global::Demo.CompositeWorker>();", generated);
        Assert.Contains("services.AddSingleton<global::Demo.IFooWorker>(serviceProvider => serviceProvider.GetRequiredService<global::Demo.CompositeWorker>());", generated);
        Assert.Contains("services.AddSingleton<global::Demo.IBarWorker>(serviceProvider => serviceProvider.GetRequiredService<global::Demo.CompositeWorker>());", generated);
    }

    [Fact]
    public void Initialize_CallbackWithClassAndInterfaceTypes_GeneratesInvocationPerInterface()
    {
        // Arrange
        const string Source = """
            using Microsoft.Extensions.DependencyInjection;
            using SecureHive.ServiceRegistration;

            namespace Demo;

            [ServiceRegistrationModule(
                ServiceLifetime.Singleton,
                MethodName = "RegisterWorkers",
                NameEndsWith = "Worker",
                AsSelfWithImplementedInterfaces = true,
                RegistrationMethodName = nameof(RegisterWorker))]
            public static partial class Registrations
            {
                private static void RegisterWorker<TClass, TInterface>(IServiceCollection services)
                    where TClass : TInterface
                {
                }
            }

            public interface IFooWorker { }
            public interface IBarWorker { }

            public sealed class CompositeWorker : IFooWorker, IBarWorker { }
            """;

        var compilation = CSharpCompilation.Create(
            "Demo",
            [CSharpSyntaxTree.ParseText(Source, CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Preview), cancellationToken: TestContext.Current.CancellationToken)],
            GetReferences(),
            new(OutputKind.DynamicallyLinkedLibrary));

        // Act
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new ServiceRegistrationGenerator());
        driver = driver.RunGenerators(compilation, TestContext.Current.CancellationToken);

        var generated = string.Join("\n", driver.GetRunResult().GeneratedTrees.Select(tree => tree.GetText().ToString()));

        // Assert
        Assert.Contains("RegisterWorker<global::Demo.CompositeWorker, global::Demo.IFooWorker>(target);", generated);
        Assert.Contains("RegisterWorker<global::Demo.CompositeWorker, global::Demo.IBarWorker>(target);", generated);
        Assert.DoesNotContain("RegisterWorker<global::Demo.CompositeWorker>(target);", generated);
    }

    [Fact]
    public void Initialize_InjectedProperties_GeneratesConstructor()
    {
        // Arrange
        const string Source = """
            using SecureHive.ServiceRegistration;

            namespace Demo;

            public interface IClock { }
            public interface ILogger { }

            public sealed partial class Worker
            {
                [Inject]
                public IClock Clock { get; }

                [Inject]
                public ILogger Logger { get; }
            }
            """;

        var parseOptions = CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Preview);
        var compilation = CSharpCompilation.Create(
            "Demo",
            [CSharpSyntaxTree.ParseText(Source, parseOptions, cancellationToken: TestContext.Current.CancellationToken)],
            GetReferences(),
            new(OutputKind.DynamicallyLinkedLibrary));

        // Act
        GeneratorDriver driver = CSharpGeneratorDriver.Create([new ServiceRegistrationGenerator().AsSourceGenerator()], parseOptions: parseOptions);
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out var diagnostics, TestContext.Current.CancellationToken);

        var generated = string.Join("\n", driver.GetRunResult().GeneratedTrees.Select(tree => tree.GetText().ToString()));

        // Assert
        Assert.Empty(diagnostics);
        Assert.Contains("public partial class Worker", generated);
        Assert.Contains("public Worker(global::Demo.IClock clock, global::Demo.ILogger logger)", generated);
        Assert.Contains("Clock = clock;", generated);
        Assert.Contains("Logger = logger;", generated);
        Assert.DoesNotContain("error CS", string.Join("\n", outputCompilation.GetDiagnostics(TestContext.Current.CancellationToken)));
    }

    [Fact]
    public void Initialize_InjectedPropertiesInBaseClass_GeneratesConstructorWithBaseCall()
    {
        // Arrange
        const string Source = """
            using SecureHive.ServiceRegistration;

            namespace Demo;

            public interface IClock { }
            public interface ILogger { }

            public abstract partial class WorkerBase
            {
                [Inject]
                public IClock Clock { get; }
            }

            public sealed partial class Worker : WorkerBase
            {
                [Inject]
                public ILogger Logger { get; }
            }
            """;

        var parseOptions = CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Preview);
        var compilation = CSharpCompilation.Create(
            "Demo",
            [CSharpSyntaxTree.ParseText(Source, parseOptions, cancellationToken: TestContext.Current.CancellationToken)],
            GetReferences(),
            new(OutputKind.DynamicallyLinkedLibrary));

        // Act
        GeneratorDriver driver = CSharpGeneratorDriver.Create([new ServiceRegistrationGenerator().AsSourceGenerator()], parseOptions: parseOptions);
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out var diagnostics, TestContext.Current.CancellationToken);

        var generated = string.Join("\n", driver.GetRunResult().GeneratedTrees.Select(tree => tree.GetText().ToString()));

        // Assert
        Assert.Empty(diagnostics);
        Assert.Contains("public WorkerBase(global::Demo.IClock clock)", generated);
        Assert.Contains("Clock = clock;", generated);
        Assert.Contains("public Worker(global::Demo.IClock clock, global::Demo.ILogger logger)", generated);
        Assert.Contains("        : base(clock)", generated);
        Assert.Contains("Logger = logger;", generated);
        Assert.DoesNotContain("error CS", string.Join("\n", outputCompilation.GetDiagnostics(TestContext.Current.CancellationToken)));
    }

    [Fact]
    public void Initialize_InjectWithTypeOverride_GeneratesConstructorWithOverriddenType()
    {
        // Arrange
        const string Source = """
            using SecureHive.ServiceRegistration;

            namespace Demo;

            public interface IClock { }
            public sealed class SystemClock : IClock { }

            public sealed partial class Worker
            {
                [Inject(typeof(SystemClock))]
                public IClock Clock { get; }
            }
            """;

        var parseOptions = CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Preview);
        var compilation = CSharpCompilation.Create(
            "Demo",
            [CSharpSyntaxTree.ParseText(Source, parseOptions, cancellationToken: TestContext.Current.CancellationToken)],
            GetReferences(),
            new(OutputKind.DynamicallyLinkedLibrary));

        // Act
        GeneratorDriver driver = CSharpGeneratorDriver.Create([new ServiceRegistrationGenerator().AsSourceGenerator()], parseOptions: parseOptions);
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out var diagnostics, TestContext.Current.CancellationToken);

        var generated = string.Join("\n", driver.GetRunResult().GeneratedTrees.Select(tree => tree.GetText().ToString()));

        // Assert
        Assert.Empty(diagnostics);
        Assert.Contains("public Worker(global::Demo.SystemClock clock)", generated);
        Assert.Contains("Clock = clock;", generated);
        Assert.DoesNotContain("error CS", string.Join("\n", outputCompilation.GetDiagnostics(TestContext.Current.CancellationToken)));
    }

    [Fact]
    public void Initialize_InjectedPropertiesInMultiplePartialDeclarations_GeneratesSingleConstructor()
    {
        // Arrange
        const string FirstSource = """
            using SecureHive.ServiceRegistration;

            namespace Demo;

            public interface IClock { }
            public interface ILogger { }

            public sealed partial class Worker
            {
                [Inject]
                public IClock Clock { get; }
            }
            """;

        const string SecondSource = """
            using SecureHive.ServiceRegistration;

            namespace Demo;

            public sealed partial class Worker
            {
                [Inject]
                public ILogger Logger { get; }
            }
            """;

        var parseOptions = CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Preview);
        var compilation = CSharpCompilation.Create(
            "Demo",
            [
                CSharpSyntaxTree.ParseText(FirstSource, parseOptions, cancellationToken: TestContext.Current.CancellationToken),
                CSharpSyntaxTree.ParseText(SecondSource, parseOptions, cancellationToken: TestContext.Current.CancellationToken),
            ],
            GetReferences(),
            new(OutputKind.DynamicallyLinkedLibrary));

        // Act
        GeneratorDriver driver = CSharpGeneratorDriver.Create([new ServiceRegistrationGenerator().AsSourceGenerator()], parseOptions: parseOptions);
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out var diagnostics, TestContext.Current.CancellationToken);

        var generatedTree = Assert.Single(driver.GetRunResult().GeneratedTrees);
        var generated = generatedTree.GetText(TestContext.Current.CancellationToken).ToString();

        // Assert
        Assert.Empty(diagnostics);
        Assert.Contains("public Worker(global::Demo.IClock clock, global::Demo.ILogger logger)", generated);
        Assert.DoesNotContain("error CS", string.Join("\n", outputCompilation.GetDiagnostics(TestContext.Current.CancellationToken)));
    }

    [Fact]
    public void Initialize_ExplicitServiceTypesAsSelfWithImplementedInterfaces_GeneratesOnlyForwardingRegistrations()
    {
        // Arrange
        const string Source = """
            using Microsoft.Extensions.DependencyInjection;
            using SecureHive.ServiceRegistration;

            namespace Demo;

            public interface IFoo { }
            public abstract class FooBase { }

            [ServiceRegistration(
                ServiceLifetime.Singleton,
                ServiceTypes = new[] { typeof(IFoo), typeof(FooBase), typeof(Foo) },
                AsSelfWithImplementedInterfaces = true)]
            public sealed class Foo : FooBase, IFoo { }
            """;

        var compilation = CSharpCompilation.Create(
            "Demo",
            [CSharpSyntaxTree.ParseText(Source, CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Preview), cancellationToken: TestContext.Current.CancellationToken)],
            GetReferences(),
            new(OutputKind.DynamicallyLinkedLibrary));

        // Act
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new ServiceRegistrationGenerator());
        driver = driver.RunGenerators(compilation, TestContext.Current.CancellationToken);

        var registrations = driver.GetRunResult().GeneratedTrees
            .SelectMany(tree => tree.GetText().ToString().Split('\n'))
            .Select(line => line.Trim())
            .Where(line => line.StartsWith("services.Add", StringComparison.Ordinal))
            .Order(StringComparer.Ordinal);

        // Assert
        Assert.Equal(
            [
                "services.AddSingleton<global::Demo.Foo, global::Demo.Foo>();",
                "services.AddSingleton<global::Demo.FooBase>(serviceProvider => serviceProvider.GetRequiredService<global::Demo.Foo>());",
                "services.AddSingleton<global::Demo.IFoo>(serviceProvider => serviceProvider.GetRequiredService<global::Demo.Foo>());",
            ],
            registrations);
    }

    private static MetadataReference[] GetReferences()
    {
        var trustedAssemblies = ((string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES"))?.Split(Path.PathSeparator) ?? [];
        return trustedAssemblies
            .Where(path => Path.GetFileName(path) is "System.Runtime.dll" or "System.Private.CoreLib.dll" or "netstandard.dll")
            .Concat(
            [
                typeof(IServiceProvider).Assembly.Location,
                typeof(Microsoft.Extensions.DependencyInjection.IServiceCollection).Assembly.Location,
                typeof(ServiceRegistrationAttribute).Assembly.Location,
            ])
            .Distinct()
            .Select(path => MetadataReference.CreateFromFile(path))
            .ToArray<MetadataReference>();
    }
}
