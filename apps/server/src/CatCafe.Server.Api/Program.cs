using CatCafe.Server.Api.Hubs;
using CatCafe.Server.Api.Services;
using CatCafe.Server.Application;
using CatCafe.Server.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Presentation services
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddProblemDetails();
builder.Services.AddSignalR();
builder.Services.AddScoped<ICafeNotificationService, CafeNotificationService>();

// Clean Architecture layer registrations
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration.GetConnectionString("DefaultConnection"));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();

app.MapControllers();
app.MapHub<CafeHub>("/hubs/cafe");

app.Run();
