namespace SecureHive.ServiceRegistration.Sample.Endpoints;

public sealed class OrderEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder app) => app.MapGet("/orders/{id:int}", (int id, IOrderService orders) => orders.GetOrder(id));
}
