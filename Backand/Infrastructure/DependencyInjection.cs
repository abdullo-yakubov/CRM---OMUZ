using Application.Abstractions;
using Infrastructure.Auth;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.Section));
        services.AddDbContext<OmuzDbContext>(o => o.UseNpgsql(configuration.GetConnectionString("Postgres"), x => x.MigrationsAssembly(typeof(OmuzDbContext).Assembly.FullName)));
        services.AddScoped<IAppDbContext>(x => x.GetRequiredService<OmuzDbContext>());
        services.AddIdentityCore<ApplicationUser>(o => { o.Password.RequiredLength = 10; o.Password.RequireDigit = true; o.Password.RequireUppercase = true; o.Password.RequireNonAlphanumeric = true; o.Lockout.MaxFailedAccessAttempts = 5; o.User.RequireUniqueEmail = true; })
            .AddRoles<ApplicationRole>().AddEntityFrameworkStores<OmuzDbContext>().AddSignInManager().AddDefaultTokenProviders();
        services.AddScoped<ITokenService, TokenService>();
        services.AddScoped<DatabaseSeeder>();
        return services;
    }
}
