namespace SecureHive.ServiceRegistration.Sample.Endpoints;

public sealed class HealthEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder app) => app.MapGet("/health", (HealthProbe probe) => probe.GetStatus());
}
