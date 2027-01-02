using System.Security.Cryptography;
using System.Text;
using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Infrastructure.Identity;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace AppointMed.Api.Infrastructure.Authentication;

public static class AuthenticationServiceCollectionExtensions
{
    public static IServiceCollection AddAuthenticationServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .PostConfigure<IHostEnvironment>((options, environment) =>
            {
                if (string.IsNullOrWhiteSpace(options.SigningKey) &&
                    (environment.IsDevelopment() || environment.IsEnvironment("Testing")))
                {
                    options.SigningKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
                }

                options.EnsureValid();
            });

        services.AddOptions<PasswordResetOptions>()
            .Bind(configuration.GetSection(PasswordResetOptions.SectionName));

        services.AddOptions<DataProtectionTokenProviderOptions>()
            .Configure<IOptions<PasswordResetOptions>>((tokenOptions, resetOptions) =>
                tokenOptions.TokenLifespan = TimeSpan.FromMinutes(resetOptions.Value.TokenLifetimeMinutes));

        services.AddDataProtection();
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, CurrentUser>();
        services.AddScoped<JwtTokenService>();
        services.AddScoped<IAuthSessionService, AuthSessionService>();
        services.AddScoped<IWebAuthCookies, WebAuthCookies>();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer();

        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((options, jwtOptionsAccessor) =>
            {
                var jwtOptions = jwtOptionsAccessor.Value;
                var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SigningKey));

                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwtOptions.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwtOptions.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = signingKey,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero,
                    NameClaimType = CustomClaimTypes.Subject,
                    RoleClaimType = CustomClaimTypes.Role,
                };

                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = async context =>
                    {
                        var subject = context.Principal?.FindFirst(CustomClaimTypes.Subject)?.Value;
                        if (!Guid.TryParse(subject, out var userId))
                        {
                            context.Fail("The access token has an invalid subject.");
                            return;
                        }

                        var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
                        var isActive = await db.Users
                            .AsNoTracking()
                            .AnyAsync(
                                user => user.Id == userId && user.IsActive,
                                context.HttpContext.RequestAborted);

                        if (!isActive)
                        {
                            context.Fail("The user account is inactive or no longer exists.");
                        }
                    },
                    OnChallenge = async context =>
                    {
                        context.HandleResponse();

                        var response = context.HttpContext.Response;
                        response.StatusCode = StatusCodes.Status401Unauthorized;
                        response.ContentType = "application/problem+json";

                        var problemDetails = ProblemDetailsFactory.Create(
                            StatusCodes.Status401Unauthorized,
                            OwnershipChecks.UnauthorizedCode,
                            "Unauthorized",
                            "Authentication is required.");

                        await response.WriteAsJsonAsync(
                            problemDetails,
                            options: null,
                            contentType: "application/problem+json",
                            cancellationToken: context.HttpContext.RequestAborted);
                    },
                    OnForbidden = async context =>
                    {
                        var response = context.HttpContext.Response;
                        response.StatusCode = StatusCodes.Status403Forbidden;
                        response.ContentType = "application/problem+json";

                        var problemDetails = ProblemDetailsFactory.Create(
                            StatusCodes.Status403Forbidden,
                            OwnershipChecks.ForbiddenCode,
                            "Forbidden",
                            "You do not have permission to perform this action.");

                        await response.WriteAsJsonAsync(
                            problemDetails,
                            options: null,
                            contentType: "application/problem+json",
                            cancellationToken: context.HttpContext.RequestAborted);
                    },
                };
            });

        services.AddAuthorization(AuthorizationPoliciesExtensions.Configure);

        return services;
    }
}
