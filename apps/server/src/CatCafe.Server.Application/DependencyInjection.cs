using CatCafe.Server.Application.Cafe.Services;
using CatCafe.Server.Application.Cats.Services;
using CatCafe.Server.Application.Common.Security;
using CatCafe.Server.Application.Users.Services;
using CatCafe.Server.Domain.Cats.Services;
using Microsoft.Extensions.DependencyInjection;

namespace CatCafe.Server.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<ITokenService, TokenService>();

        services.AddScoped<ICatCreationDomainService, CatCreationDomainService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<ICatService, CatService>();
        services.AddScoped<ICafeService, CafeService>();

        return services;
    }
}
