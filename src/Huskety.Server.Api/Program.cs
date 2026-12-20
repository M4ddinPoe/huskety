using Huskety.Server.Api.Endpoints;

var builder = WebApplication.CreateBuilder(args);

var app = builder.Build();

app.MapStatusEndpoints();

await app.RunAsync();
