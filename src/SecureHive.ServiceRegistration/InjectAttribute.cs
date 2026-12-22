namespace SecureHive.ServiceRegistration;

[AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = false)]
public sealed class InjectAttribute : Attribute
{
    public InjectAttribute()
    {
    }

    public InjectAttribute(Type type)
    {
        Type = type;
    }

    public Type? Type { get; set; }
}
