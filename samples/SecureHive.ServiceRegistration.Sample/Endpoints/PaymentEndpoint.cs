namespace SecureHive.ServiceRegistration.Sample.Endpoints;

public sealed class PaymentEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/payments/{provider}", (
            string provider,
            [FromKeyedServices("stripe")] IPaymentProvider stripe,
            [FromKeyedServices("paypal")] IPaymentProvider paypal) =>
        {
            var selected = provider.Equals("paypal", StringComparison.OrdinalIgnoreCase) ? paypal : stripe;
            return selected.Charge(49.95m);
        });
    }
}
