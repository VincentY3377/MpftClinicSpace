using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using MpftClinicSpace.Tests.Fakes;
using MpftClinicSpace.Web.Data;
using MpftClinicSpace.Web.Services.Email;

namespace MpftClinicSpace.Tests.Integration;

/// <summary>
/// Runs the real application in memory with an in-memory database and a fake email
/// sender. The "Testing" environment seeds the demo users and the location data.
/// </summary>
public sealed class ClinicSpaceWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = $"ClinicSpaceTests-{Guid.NewGuid()}";

    public FakeEmailSender EmailSender { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Security:LoginAttemptsPerMinute", "1000");

        builder.ConfigureTestServices(services =>
        {
            // Swap SQL Server for the in-memory provider. Since EF Core 9 the provider
            // configuration is also registered as IDbContextOptionsConfiguration<T>.
            services.RemoveAll<DbContextOptions<ClinicSpaceDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<ClinicSpaceDbContext>>();
            services.AddDbContext<ClinicSpaceDbContext>(options => options.UseInMemoryDatabase(_databaseName));

            services.RemoveAll<IEmailSender>();
            services.AddSingleton<IEmailSender>(EmailSender);
        });
    }

    /// <summary>A client that keeps cookies and does not follow redirects, so tests can check them.</summary>
    public HttpClient CreateBrowserClient() => CreateClient(new WebApplicationFactoryClientOptions
    {
        AllowAutoRedirect = false,
        BaseAddress = new Uri("https://localhost")
    });
}
