using CatCafe.Server.Api.Hubs;
using CatCafe.Server.Api.Services;
using CatCafe.Server.Application;
using CatCafe.Server.Infrastructure;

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
}

app.UseHttpsRedirection();
app.UseAuthorization();

app.MapHealthChecks("/health/live");
app.MapHealthChecks("/health/ready");

app.MapControllers();
app.MapHub<CafeHub>("/hubs/cafe");

app.Run();
