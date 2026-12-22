using Microsoft.Extensions.DependencyInjection;

namespace SecureHive.ServiceRegistration;

[AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = false)]
public sealed class ServiceRegistrationAttribute(ServiceLifetime lifetime) : Attribute
{
    public ServiceLifetime Lifetime { get; } = lifetime;

    public Type[] ServiceTypes { get; set; } = [];

    public bool AsSelf { get; set; }

    public bool AsImplementedInterfaces { get; set; }

    public bool AsSelfWithImplementedInterfaces { get; set; }

    public string? Name { get; set; }
}
