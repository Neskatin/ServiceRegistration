using SecureHive.ServiceRegistration.Generated;
using SecureHive.ServiceRegistration.Sample;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddServiceRegistrations()
    .AddApplicationServices()
    .AddNamedPaymentProviders();

var app = builder.Build();

app.MapMinimalApiEndpoints();

app.Run();
