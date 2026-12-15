using System.Security.Claims;
using System.Text;
using AssetControl.Application.Interfaces.Repositories;
using AssetControl.Application.Interfaces.Services;
using AssetControl.Infrastructure.Authentication;
using AssetControl.Infrastructure.Identity;
using AssetControl.Infrastructure.Persistence;
using AssetControl.Infrastructure.Repositories;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace AssetControl.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        var connection = config.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Configure ConnectionStrings:Default with User Secrets.");
        var jwt = config.GetSection("Jwt").Get<JwtSettings>() ?? new();

        if (Encoding.UTF8.GetByteCount(jwt.SigningKey) < 32)
            throw new InvalidOperationException("Configure Jwt:SigningKey with at least 32 random bytes.");

        services.Configure<JwtSettings>(config.GetSection("Jwt"));
        services.AddDbContext<AppDbContext>(o => o.UseSqlServer(connection));

        services.AddIdentityCore<ApplicationUser>(o =>
        {
            o.Password.RequiredLength = 12;
            o.Password.RequireDigit = true;
            o.Password.RequireUppercase = true;
            o.Password.RequireLowercase = true;
            o.Password.RequireNonAlphanumeric = true;
            o.User.RequireUniqueEmail = true;
            o.Lockout.MaxFailedAccessAttempts = 5;
            o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        })
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<AppDbContext>();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
        {
            o.MapInboundClaims = false;
            o.TokenValidationParameters = new()
            {
                ValidateIssuer = true,
                ValidIssuer = jwt.Issuer,
                ValidateAudience = true,
                ValidAudience = jwt.Audience,
                ValidateLifetime = true,
                RequireExpirationTime = true,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
                ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                ClockSkew = TimeSpan.FromSeconds(15),
                NameClaimType = ClaimTypes.Name,
                RoleClaimType = ClaimTypes.Role
            };

            o.Events = new JwtBearerEvents
            {
                OnTokenValidated = async context =>
                {
                    var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
                    var id = context.Principal?.FindFirst("sub")?.Value;
                    var stamp = context.Principal?.FindFirst("stamp")?.Value;

                    if (id == null || !await db.Users.AsNoTracking()
                        .AnyAsync(
                            u => u.Id == id && u.IsActive && u.SecurityStamp == stamp,
                            context.HttpContext.RequestAborted))
                        context.Fail("Session revoked.");
                }
            };
        });

        services.AddScoped<IAssetRepository, AssetRepository>();
        services.AddScoped<IDirectoryRepository, DirectoryRepository>();
        services.AddScoped<IHistoryRepository, HistoryRepository>();
        services.AddScoped<IIdentityGateway, IdentityGateway>();
        services.AddScoped<AdminProvisioner>();

        return services;
    }
}
