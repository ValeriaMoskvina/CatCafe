using CatCafe.CatsBrain.Application;
using CatCafe.CatsBrain.Host;
using CatCafe.CatsBrain.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHostedService<SimulationHostedService>();

var app = builder.Build();

await app.RunAsync();
