using Microsoft.Extensions.DependencyInjection;

namespace SecureHive.ServiceRegistration;

[AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = false)]
public sealed class ServiceRegistrationModuleAttribute(ServiceLifetime lifetime) : Attribute
{
    public ServiceLifetime Lifetime { get; } = lifetime;

    public string MethodName { get; set; } = "AddServices";

    public Type? AssignableTo { get; set; }

    public Type? HasInterface { get; set; }

    public string? NamespaceStartsWith { get; set; }

    public string? NameStartsWith { get; set; }

    public string? NameEndsWith { get; set; }

    public string? NameContains { get; set; }

    public bool AsSelf { get; set; }

    public bool AsImplementedInterfaces { get; set; } = true;

    public bool AsSelfWithImplementedInterfaces { get; set; }

    public string? Name { get; set; }

    public Type? ExtensionTargetType { get; set; }

    public string? RegistrationMethodName { get; set; }
}
