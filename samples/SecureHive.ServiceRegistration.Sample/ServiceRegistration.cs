namespace SecureHive.ServiceRegistration.Sample;

[ServiceRegistrationModule(
    ServiceLifetime.Scoped,
    MethodName = "AddApplicationServices",
    NamespaceStartsWith = "SecureHive.ServiceRegistration.Sample",
    NameEndsWith = "Service",
    AsImplementedInterfaces = true)]
[ServiceRegistrationModule(
    ServiceLifetime.Singleton,
    MethodName = "AddNamedPaymentProviders",
    HasInterface = typeof(IPaymentProvider),
    NameContains = "Stripe",
    AsImplementedInterfaces = true,
    Name = "stripe")]
[ServiceRegistrationModule(
    ServiceLifetime.Singleton,
    MethodName = "MapMinimalApiEndpoints",
    HasInterface = typeof(Endpoints.IEndpoint),
    NameEndsWith = "Endpoint",
    AsImplementedInterfaces = false,
    ExtensionTargetType = typeof(IEndpointRouteBuilder),
    RegistrationMethodName = nameof(MapEndpoint))]
public static partial class ServiceRegistration
{
    private static void MapEndpoint<TEndpoint>(IEndpointRouteBuilder app)
        where TEndpoint : Endpoints.IEndpoint => TEndpoint.MapEndpoint(app);
}
