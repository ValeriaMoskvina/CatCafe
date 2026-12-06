using System.Text;
using CatCafe.Contracts;
using CatCafe.Contracts.Events;
using CatCafe.Contracts.Models;
using CatCafe.Server.Api.Filters;
using CatCafe.Server.Api.HealthChecks;
using CatCafe.Server.Api.Logging;
using CatCafe.Server.Api.Middleware;
using CatCafe.Server.Application;
using CatCafe.Server.Application.Configuration;
using CatCafe.Server.Domain.Maps;
using CatCafe.Server.Infrastructure;
using CatCafe.Server.Infrastructure.Configuration;
using CatCafe.Server.Infrastructure.Hubs;
using CatCafe.Server.Infrastructure.Persistence;
using CatCafe.Server.Infrastructure.Persistence.Outbox;
using MassTransit;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Prometheus;
using Serilog;
using Serilog.Events;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, services, configuration) =>
{
    var env = context.HostingEnvironment.EnvironmentName;
    var version = typeof(Program).Assembly.GetName().Version?.ToString() ?? "1.0.0";

    configuration
        .MinimumLevel.Information()
        .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
        .MinimumLevel.Override("Microsoft.Hosting.Lifetime", LogEventLevel.Information)
        .MinimumLevel.Override("System", LogEventLevel.Warning)
        .Enrich.FromLogContext()
        .WriteTo.Console(new CatCafeJsonFormatter("catcafe-server", version, env));
});

var otlpEndpoint = builder.Configuration["Otel:Endpoint"]
    ?? Environment.GetEnvironmentVariable("OTEL_EXPORTER_OTLP_ENDPOINT")
    ?? "http://localhost:4317";

builder.Services.AddOpenTelemetry()
    .ConfigureResource(resource => resource
        .AddService(
            serviceName: "catcafe-server",
            serviceVersion: typeof(Program).Assembly.GetName().Version?.ToString() ?? "1.0.0")
        .AddAttributes(new Dictionary<string, object>
        {
            ["deployment.environment"] = builder.Environment.EnvironmentName
        }))
    .WithTracing(tracing =>
    {
        tracing
            .AddAspNetCoreInstrumentation(options =>
            {
                options.Filter = httpContext => !httpContext.Request.Path.StartsWithSegments("/health");
                options.RecordException = true;
            })
            .AddHttpClientInstrumentation(options =>
            {
                options.RecordException = true;
            })
            .AddSource("MassTransit")
            .AddSource("Npgsql")
            .AddSource("CatCafe.Server");

        if (builder.Environment.IsDevelopment())
        {
            tracing.SetSampler(new AlwaysOnSampler());
        }
        else
        {
            tracing.SetSampler(new ParentBasedSampler(new TraceIdRatioBasedSampler(0.2)));
        }

        tracing.AddOtlpExporter(options =>
        {
            options.Endpoint = new Uri(otlpEndpoint);
            options.Protocol = OpenTelemetry.Exporter.OtlpExportProtocol.Grpc;
        });
    });

builder.Services.AddControllers(options =>
{
    options.Filters.Add<ValidationActionFilter>();
})
.AddJsonOptions(options =>
{
    options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddSignalR();

var healthChecksBuilder = builder.Services.AddHealthChecks();
var dbConnectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? builder.Configuration.GetConnectionString("Postgres");

if (!string.IsNullOrWhiteSpace(dbConnectionString))
{
    healthChecksBuilder.AddNpgSql(
        dbConnectionString,
        name: "postgresql",
        tags: new[] { "ready" },
        timeout: TimeSpan.FromSeconds(5));
}

var rabbitMqOptions = builder.Configuration
    .GetSection(RabbitMqOptions.SectionName)
    .Get<RabbitMqOptions>() ?? new RabbitMqOptions();

builder.Services.AddSingleton(_ => new RabbitMqHealthCheckConnectionProvider(
    rabbitMqOptions.HostName,
    rabbitMqOptions.Port,
    rabbitMqOptions.VirtualHost,
    rabbitMqOptions.UserName,
    rabbitMqOptions.Password));

healthChecksBuilder.AddRabbitMQ(
    sp => sp.GetRequiredService<RabbitMqHealthCheckConnectionProvider>().GetConnectionAsync(),
    name: "rabbitmq",
    tags: new[] { "ready" },
    timeout: TimeSpan.FromSeconds(5));

var corsOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? new[] { "http://localhost:3000", "http://localhost:5173", "http://127.0.0.1:3000", "http://127.0.0.1:5173" };

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins(corsOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer();

builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IConfiguration, IHostEnvironment>((options, configuration, environment) =>
    {
        var configuredKey = configuration["Jwt:SecretKey"];
        if (string.IsNullOrWhiteSpace(configuredKey))
        {
            configuredKey = configuration["Jwt:Key"];
        }

        var jwtKey = !string.IsNullOrWhiteSpace(configuredKey)
            ? configuredKey
            : (environment.IsDevelopment()
                ? "CatCafeSuperSecretKeyForJwtSigning1234567890!"
                : throw new InvalidOperationException("Ключ JWT не сконфигурирован в настройках окружения."));

        var jwtIssuer = configuration["Jwt:Issuer"] ?? "CatCafeServer";
        var jwtAudience = configuration["Jwt:Audience"] ?? "CatCafeClient";

        options.RequireHttpsMetadata = !environment.IsDevelopment();
        options.SaveToken = true;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,
            ValidateAudience = true,
            ValidAudience = jwtAudience,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ClockSkew = TimeSpan.FromMinutes(1)
        };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;
                if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
                {
                    context.Token = accessToken;
                }
                return Task.CompletedTask;
            },
            OnChallenge = async context =>
            {
                context.HandleResponse();
                var problemDetailsService = context.HttpContext.RequestServices.GetRequiredService<IProblemDetailsService>();
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await problemDetailsService.WriteAsync(new ProblemDetailsContext
                {
                    HttpContext = context.HttpContext,
                    ProblemDetails =
                    {
                        Status = StatusCodes.Status401Unauthorized,
                        Title = "Unauthorized",
                        Type = "https://httpstatuses.com/401",
                        Detail = "Пользователь не авторизован. Пожалуйста, выполните вход в систему."
                    }
                });
            },
            OnForbidden = async context =>
            {
                var problemDetailsService = context.HttpContext.RequestServices.GetRequiredService<IProblemDetailsService>();
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await problemDetailsService.WriteAsync(new ProblemDetailsContext
                {
                    HttpContext = context.HttpContext,
                    ProblemDetails =
                    {
                        Status = StatusCodes.Status403Forbidden,
                        Title = "Forbidden",
                        Type = "https://httpstatuses.com/403",
                        Detail = "У вас нет прав для доступа к этому ресурсу."
                    }
                });
            }
        };
    })
    .ValidateOnStart();

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "CatCafe Server API",
        Version = "v1",
        Description = "CatCafe Clean Architecture API with JWT Authentication & SignalR"
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        Description = "Вставьте JWT токен (полученный из ответа /api/v1/auth/login). Префикс 'Bearer' добавляется автоматически."
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

builder.Services.Configure<CatOptions>(builder.Configuration.GetSection(CatOptions.SectionName));
builder.Services.Configure<FeatureFlagsOptions>(builder.Configuration.GetSection(FeatureFlagsOptions.SectionName));
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseSerilogRequestLogging(options =>
{
    options.GetLevel = (httpContext, _, ex) =>
    {
        if (ex != null || httpContext.Response.StatusCode >= 500)
        {
            return LogEventLevel.Error;
        }

        var path = httpContext.Request.Path;
        if (path.StartsWithSegments("/health") || path.StartsWithSegments("/metrics"))
        {
            return LogEventLevel.Debug;
        }

        return LogEventLevel.Information;
    };
});
app.UseMiddleware<HttpMetricsMiddleware>();
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<CatCafeDbContext>();
    await dbContext.Database.MigrateAsync();

    if (!await dbContext.Maps.AnyAsync())
    {
        await dbContext.Maps.AddAsync(new Map(
            Guid.Parse("00000000-0000-0000-0000-000000000001"),
            "Main Hall",
            100,
            100));
        await dbContext.SaveChangesAsync();
    }
}

app.UseHttpsRedirection();

app.UseCors();

app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false
});
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
});
app.MapMetrics("/metrics");

app.MapControllers();
app.MapHub<CafeHub>("/hubs/cafe");

app.Lifetime.ApplicationStarted.Register(() =>
{
    _ = Task.Run(async () =>
    {
        var stoppingToken = app.Lifetime.ApplicationStopping;
        var retryOptions = app.Services.GetService<Microsoft.Extensions.Options.IOptions<RabbitMqOptions>>()?.Value.Retry
            ?? new RabbitMqRetryOptions();
        var logger = app.Services.GetRequiredService<ILogger<Program>>();
        var attempt = 0;

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = app.Services.CreateScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<CatCafeDbContext>();
                var publishEndpoint = scope.ServiceProvider.GetRequiredService<IPublishEndpoint>();

                var aliveCats = await dbContext.Cats
                    .AsNoTracking()
                    .Where(c => c.State.Health > 0 && (c.State.DeathTime == default || c.State.DeathTime > DateTimeOffset.UtcNow))
                    .ToListAsync(stoppingToken);

                if (aliveCats.Count > 0)
                {
                    logger.LogInformation("Startup: republishing CatCreatedIntegrationEvent for {Count} alive cats to RabbitMQ...", aliveCats.Count);
                    foreach (var cat in aliveCats)
                    {
                        var integrationEvent = new CatCreatedIntegrationEvent(
                            EventId: Guid.NewGuid(),
                            CatId: cat.Id,
                            OwnerId: cat.OwnerId,
                            Name: cat.Name,
                            Breed: cat.Breed.ToString(),
                            CoatColor: cat.Color.ToString(),
                            Gender: cat.Gender.ToString(),
                            Character: cat.Character.Type.ToString(),
                            Coefficients: new CatCoefficientsDto(
                                cat.Coefficients.Tactility,
                                cat.Coefficients.Happiness,
                                cat.Coefficients.Satiety),
                            InitialPosition: new PositionDto(
                                cat.CurrentPosition.X,
                                cat.CurrentPosition.Y),
                            OccurredOn: cat.Birthday,
                            Health: cat.State.Health,
                            Hunger: cat.State.Hunger,
                            Happiness: cat.State.Happiness,
                            DeathTime: cat.State.DeathTime);

                        await publishEndpoint.Publish(integrationEvent, ctx => ctx.SetRoutingKey(EventRoutingKeys.CatCreated), stoppingToken);
                    }
                    logger.LogInformation("Startup: successfully republished CatCreatedIntegrationEvent for alive cats.");
                }

                break;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                logger.LogInformation("Startup republish loop stopped due to application shutdown.");
                break;
            }
            catch (Exception ex) when (OutboxProcessorBackgroundService.IsBrokerConnectionException(ex))
            {
                attempt++;
                var delay = retryOptions.GetDelay(attempt);
                logger.LogWarning(
                    "RabbitMQ is unavailable during startup republish (attempt {Attempt}). Waiting {DelayMs}ms before retrying...",
                    attempt,
                    (int)delay.TotalMilliseconds);

                try
                {
                    await Task.Delay(delay, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    logger.LogInformation("Startup republish loop wait cancelled due to application shutdown.");
                    break;
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Startup: unhandled error while republishing alive cats to RabbitMQ.");
                break;
            }
        }
    });
});

app.Run();

public partial class Program { }

