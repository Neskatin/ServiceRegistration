namespace SecureHive.ServiceRegistration.Sample.Endpoints;

public interface IEndpoint
{
    static abstract void MapEndpoint(IEndpointRouteBuilder app);
}
