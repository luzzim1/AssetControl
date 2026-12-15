using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using AssetControl.API.Authentication;
using AssetControl.API.Extensions;
using AssetControl.API.Middlewares;
using AssetControl.Application.Interfaces.Services;
using AssetControl.Application.Services;
using AssetControl.Infrastructure;
using AssetControl.Infrastructure.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddControllersWithViews(o =>
    {
        o.Filters.Add<AutoValidateAntiforgeryTokenAttribute>();
        o.Filters.Add<DatabaseTransactionFilter>();
    })
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ExceptionHandler>();

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddScoped<AssetService>();
builder.Services.AddScoped<DirectoryService>();
builder.Services.AddScoped<MaintenanceService>();
builder.Services.AddScoped<ReportService>();
builder.Services.AddScoped<IAuthService, AuthService>();

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddAuthorization();

builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = SessionCookie.AntiforgeryHeader;
    options.Cookie.Name = SessionCookie.AntiforgeryName;
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.Path = "/";
});

builder.Services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
{
    options.Events.OnMessageReceived = context =>
    {
        context.Token = context.Request.Cookies[SessionCookie.Name];

        return Task.CompletedTask;
    };
    options.Events.OnChallenge = context =>
    {
        SessionCookie.Delete(context.Response);

        return Task.CompletedTask;
    };
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = 429;
    options.AddPolicy(
        "login",
        context => RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));

    options.OnRejected = async (context, ct) =>
    {
        context.HttpContext.Response.StatusCode = 429;

        await context.HttpContext.Response.WriteAsJsonAsync(
            new
            {
                title = "Muitas tentativas. Aguarde um minuto.",
                status = 429
            },
            ct);
    };
});

builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(o =>
{
    o.OperationFilter<AntiforgeryOperationFilter>();

    o.SwaggerDoc(
        "v1",
        new OpenApiInfo
        {
            Title = "AssetControl API",
            Version = "v1",
            Description = "Gestão de ativos de TI. JWT de 15 minutos; logout revoga todas as sessões do usuário."
        });

    o.AddSecurityDefinition(
        "Session",
        new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.ApiKey,
            In = ParameterLocation.Cookie,
            Name = SessionCookie.Name,
            Description = "JWT HttpOnly enviado pelo navegador após o login. Escritas exigem X-CSRF-TOKEN obtido em /api/auth/csrf."
        });

    o.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        [new OpenApiSecurityScheme
        {
            Reference = new OpenApiReference
            {
                Type = ReferenceType.SecurityScheme,
                Id = "Session"
            }
        }] = []
    });
});

var app = builder.Build();

if (args.Contains("--provision-admin"))
{
    using var scope = app.Services.CreateScope();

    string Required(string key) =>
        builder.Configuration[key] ?? throw new InvalidOperationException($"Configure {key} for this command.");

    await scope.ServiceProvider.GetRequiredService<AdminProvisioner>().ProvisionAsync(
        Required("Provision:Email"),
        Required("Provision:Password"),
        Required("Provision:Name"),
        CancellationToken.None);

    Console.WriteLine("Administrator provisioned. Remove provisioning secrets.");

    return;
}

app.UseExceptionHandler();
app.UseStatusCodePages();

if (!app.Environment.IsDevelopment())
    app.UseHsts();

app.UseHttpsRedirection();

app.Use(async (context, next) =>
{
    // Exception handling can clear response headers; apply them when the response actually starts.
    context.Response.OnStarting(() =>
    {
        context.Response.Headers["X-Content-Type-Options"] = "nosniff";
        context.Response.Headers["X-Frame-Options"] = "DENY";
        context.Response.Headers["Referrer-Policy"] = "same-origin";
        context.Response.Headers["Content-Security-Policy"] =
            "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; font-src 'self'; connect-src 'self'; frame-ancestors 'none'; base-uri 'self'; form-action 'self'";

        if (context.Request.Path.StartsWithSegments("/api"))
            context.Response.Headers.CacheControl = "no-store";

        return Task.CompletedTask;
    });

    await next();
});

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();
app.Run();

public partial class Program;
