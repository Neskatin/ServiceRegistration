namespace SecureHive.ServiceRegistration.Sample;

public interface IGreetingService
{
    string Greet(string name);
}

public sealed class GreetingService : IGreetingService
{
    public string Greet(string name) => $"Hello {name}";
}

public abstract partial class BaseOrderService
{
    [Inject]
    protected IGreetingService Greeting { get; }
}

public interface IOrderService
{
    object GetOrder(int id);
}

public sealed partial class OrderService : BaseOrderService, IOrderService
{
    [Inject]
    public IClock Clock { get; }

    public object GetOrder(int id) => new
    {
        Id = id,
        Status = "Processing",
        CheckedAt = Clock.Now
    };
}

public interface IClock
{
    DateTimeOffset Now { get; }
}

[ServiceRegistration(ServiceLifetime.Singleton, AsSelf = true, AsImplementedInterfaces = true)]
public sealed class SystemClock : IClock
{
    public DateTimeOffset Now => DateTimeOffset.UtcNow;
}

[ServiceRegistration(ServiceLifetime.Singleton, AsSelf = true)]
public sealed class HealthProbe
{
    public object GetStatus() => new
    {
        Status = "Healthy",
        CheckedAt = DateTimeOffset.UtcNow
    };
}

public interface IPaymentProvider
{
    object Charge(decimal amount);
}

public sealed class StripePaymentProvider : IPaymentProvider
{
    public object Charge(decimal amount) => new
    {
        Provider = "Stripe",
        Amount = amount,
        TransactionId = Guid.NewGuid()
    };
}

[ServiceRegistration(ServiceLifetime.Singleton, ServiceTypes = [typeof(IPaymentProvider)], Name = "paypal")]
public sealed class PaypalPaymentProvider : IPaymentProvider
{
    public object Charge(decimal amount) => new
    {
        Provider = "PayPal",
        Amount = amount,
        TransactionId = Guid.NewGuid()
    };
}
