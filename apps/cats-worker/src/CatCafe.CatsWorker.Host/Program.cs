using CatCafe.CatsWorker.Application;
using CatCafe.CatsWorker.Host;
using CatCafe.CatsWorker.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHostedService<VitalsHostedService>();

var app = builder.Build();

await app.RunAsync();
