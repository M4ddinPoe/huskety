using Huskety.Server.Api.Composition;

var builder = WebApplication.CreateBuilder(args);
builder.AddHuskety();

var app = builder.Build();

return await app.RunHusketyAsync();
