using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using MpftClinicSpace.Web.Data;
using MpftClinicSpace.Web.Domain;
using MpftClinicSpace.Web.Security;
using MpftClinicSpace.Web.Services;
using MpftClinicSpace.Web.Services.Email;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;


var builder = WebApplication.CreateBuilder(args);

//*Do it globally instead of applying [ValidateAntiForgeryToken] on each action.
// MVC. Every POST, PUT and DELETE must carry a valid antiforgery token (CSRF protection).
builder.Services
    .AddControllersWithViews(options => options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()))
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();

// Data
builder.Services.AddDbContext<ClinicSpaceDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Application services
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.Configure<AppOptions>(builder.Configuration.GetSection(AppOptions.SectionName));
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<ILocationService, LocationService>();
builder.Services.AddScoped<IRequestService, RequestService>();
builder.Services.AddScoped<IRequestNotificationService, RequestNotificationService>();
builder.Services.AddEmail(builder.Configuration);

// Authentication: a lightweight cookie scheme for the exercise. In a live environment this
// would be replaced with Microsoft Entra ID (OpenID Connect) via Microsoft.Identity.Web.
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.Cookie.Name = "MpftClinicSpace.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;

        // API callers get status codes, not redirects to the sign-in page.
        options.Events = new CookieAuthenticationEvents
        {
            OnRedirectToLogin = context =>
            {
                if (context.Request.IsApiRequest())
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                }
                else
                {
                    context.Response.Redirect(context.RedirectUri);
                }

                return Task.CompletedTask;
            },
            OnRedirectToAccessDenied = context =>
            {
                if (context.Request.IsApiRequest())
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                }
                else
                {
                    context.Response.Redirect(context.RedirectUri);
                }

                return Task.CompletedTask;
            }
        };
    });

// Secure by default: every endpoint needs a signed-in user unless marked [AllowAnonymous].
//* 
//"Any signed-in user": no attribute needed. The fallback covers it, and it covers it even if you forget, which is the point.
//"Only certain roles": you must add [Authorize(Roles = ...)].
//"No sign-in needed": you must add [AllowAnonymous]."Any signed-in user": no attribute needed. 
//so this is a fallback to play safe
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
});

//*
//This uses .NET’s built-in rate limiter: 10 sign-in attempts per minute per IP address, applied
//only to the login POST via [EnableRateLimiting]. It slows down password guessing. The limit
//is read from configuration so the tests can raise it.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy(RateLimitPolicies.Login, httpContext =>
    {
        var permitLimit = httpContext.RequestServices
            .GetRequiredService<IConfiguration>()
            .GetValue("Security:LoginAttemptsPerMinute", 10);

        return RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = permitLimit,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            });
    });
});

builder.Services.AddHealthChecks().AddDbContextCheck<ClinicSpaceDbContext>();

var app = builder.Build();

//*
//Dev Only
//In a live environment, you don’t want the app altering its own schema as it starts: it’s harder
//to review, and with multiple instances you get race conditions.
if (app.Environment.IsDevelopment() || app.Environment.IsEnvironment("Testing"))
{
    await DbInitialiser.InitialiseAsync(app.Services, seedDemoUsers: true);
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseSecurityHeaders();
app.UseHttpsRedirection();

// Friendly HTML pages for 403, 404 and 429. API routes keep their plain status codes.
app.UseWhen(
    context => !context.Request.IsApiRequest(),
    branch => branch.UseStatusCodePagesWithReExecute("/Home/StatusCode/{0}"));

app.UseStaticFiles();
app.UseRequestLocalization("en-GB");
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health").AllowAnonymous();
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

// Makes Program visible to WebApplicationFactory in the integration tests.
public partial class Program
{
}
