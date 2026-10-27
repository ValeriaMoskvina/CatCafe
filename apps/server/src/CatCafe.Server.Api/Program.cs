using CatCafe.Server.Api.Hubs;
using CatCafe.Server.Api.Services;
using CatCafe.Server.Application;
using CatCafe.Server.Infrastructure;
using CatCafe.Server.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddProblemDetails();
builder.Services.AddSignalR();
builder.Services.AddHealthChecks();
builder.Services.AddScoped<ICafeNotificationService, CafeNotificationService>();

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();

    using var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<CatCafeDbContext>();
    if (dbContext.Database.IsRelational())
    {
        dbContext.Database.EnsureCreated();
    }
}

app.UseHttpsRedirection();
app.UseAuthorization();

app.MapHealthChecks("/health/live");
app.MapHealthChecks("/health/ready");

app.MapControllers();
app.MapHub<CafeHub>("/hubs/cafe");

app.Run();
