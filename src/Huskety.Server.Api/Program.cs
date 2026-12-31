using Huskety.Server.Api.Composition;

if (HealthProbe.IsRequested(args))
{
    return await HealthProbe.RunAsync(HealthProbe.DefaultAddress);
}

var builder = WebApplication.CreateBuilder(args);
builder.AddHuskety();

var app = builder.Build();

return await app.RunHusketyAsync();
