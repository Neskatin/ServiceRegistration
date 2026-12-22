namespace SecureHive.ServiceRegistration.Sample.Endpoints;

public sealed class GreetingEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/", (IGreetingService greetings, IClock clock) => new
        {
            Message = greetings.Greet("SecureHive"),
            Time = clock.Now
        });
    }
}
