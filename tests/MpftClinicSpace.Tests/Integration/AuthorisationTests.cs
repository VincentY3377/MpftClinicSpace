using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MpftClinicSpace.Web.Data;
using MpftClinicSpace.Web.Domain;
using MpftClinicSpace.Web.Services;

namespace MpftClinicSpace.Tests.Integration;

public class AuthorisationTests(ClinicSpaceWebApplicationFactory factory) : IClassFixture<ClinicSpaceWebApplicationFactory>
{
    [Fact]
    public async Task AnonymousUser_IsSentToSignIn()
    {
        var client = factory.CreateBrowserClient();

        var response = await client.GetAsync("/Requests");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/Account/Login", response.Headers.Location!.ToString());
    }

    [Fact]
    public async Task AnonymousUser_CallingTheApi_Gets401()
    {
        var client = factory.CreateBrowserClient();

        var response = await client.GetAsync("/api/locations/regions");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task WrongPassword_ShowsAnError()
    {
        var client = factory.CreateBrowserClient();

        var response = await HtmlForm.PostFormAsync(client, "/Account/Login", "/Account/Login", new Dictionary<string, string>
        {
            ["Username"] = TestUsers.Requester,
            ["Password"] = "not-the-password"
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("The email address or password is incorrect", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Requester_CannotOpenAdminPages()
    {
        var client = factory.CreateBrowserClient();
        await HtmlForm.SignInAsync(client, TestUsers.Requester, TestUsers.RequesterPassword);

        var response = await client.GetAsync("/admin/requests");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/Account/AccessDenied", response.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Administrator_CanOpenAdminPages()
    {
        var client = factory.CreateBrowserClient();
        await HtmlForm.SignInAsync(client, TestUsers.Administrator, TestUsers.AdministratorPassword);

        var response = await client.GetAsync("/admin/requests");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Requester_CannotSeeAnotherRequestersRequest()
    {
        var otherUsersRequestId = await CreateRequestForAsync(TestUsers.OtherRequester);
        var client = factory.CreateBrowserClient();
        await HtmlForm.SignInAsync(client, TestUsers.Requester, TestUsers.RequesterPassword);

        var page = await client.GetAsync($"/Requests/Details/{otherUsersRequestId}");
        var api = await client.GetAsync($"/api/requests/{otherUsersRequestId}");

        Assert.Equal(HttpStatusCode.NotFound, page.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, api.StatusCode);
    }

    private async Task<int> CreateRequestForAsync(string username)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ClinicSpaceDbContext>();
        var service = scope.ServiceProvider.GetRequiredService<IRequestService>();

        var user = await db.Users.SingleAsync(u => u.Username == username);
        var building = await db.Buildings.Include(b => b.Site).FirstAsync();
        var start = DateTime.Today.AddDays(7).AddHours(9);

        var result = await service.CreateAsync(user.Id, new CreateRequestCommand(
            "TEST01", "Budget Holder", "budget@test.example",
            building.Site.RegionId, building.SiteId, building.Id,
            start, start.AddHours(2), false, false, null, AcceptTerms: true));

        Assert.True(result.Succeeded);
        return result.Value;
    }
}
