using CatCafe.CatsWorker.Application;
using CatCafe.CatsWorker.Host;
using CatCafe.CatsWorker.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = Host.CreateApplicationBuilder(args);

// Регистрация слоев по правилам Clean Architecture
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// Фоновый воркер пересчета виталов
builder.Services.AddHostedService<VitalsHostedService>();

var app = builder.Build();

await app.RunAsync();
