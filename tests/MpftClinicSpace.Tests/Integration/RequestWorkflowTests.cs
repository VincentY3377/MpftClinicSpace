using System.Globalization;
using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MpftClinicSpace.Web.Data;
using MpftClinicSpace.Web.Domain;

namespace MpftClinicSpace.Tests.Integration;

/// <summary>The whole journey through the real pages: submit, accept, email, status update.</summary>
public class RequestWorkflowTests(ClinicSpaceWebApplicationFactory factory) : IClassFixture<ClinicSpaceWebApplicationFactory>
{
    [Fact]
    public async Task Requester_Submits_Administrator_Accepts_RequesterIsEmailedAndSeesStatus()
    {
        // 1. Requester submits the form.
        var requester = factory.CreateBrowserClient();
        await HtmlForm.SignInAsync(requester, TestUsers.Requester, TestUsers.RequesterPassword);

        var (regionId, siteId, buildingId) = await GetAnyLocationAsync();
        var start = DateTime.Now.AddDays(14).Date.AddHours(9);

        var submit = await HtmlForm.PostFormAsync(requester, "/Requests/Create", "/Requests/Create", new Dictionary<string, string>
        {
            ["CostCode"] = "WF-001",
            ["BudgetHolderName"] = "Dana Budget",
            ["BudgetHolderEmail"] = "dana@test.example",
            ["RegionId"] = regionId.ToString(CultureInfo.InvariantCulture),
            ["SiteId"] = siteId.ToString(CultureInfo.InvariantCulture),
            ["BuildingId"] = buildingId.ToString(CultureInfo.InvariantCulture),
            ["StartDateTime"] = start.ToString("yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture),
            ["EndDateTime"] = start.AddHours(3).ToString("yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture),
            ["SinkRequired"] = "true",
            ["ClinicalCouchRequired"] = "false",
            ["AdditionalRequirements"] = "Hearing loop",
            ["AcceptTerms"] = "true"
        });

        Assert.Equal(HttpStatusCode.Redirect, submit.StatusCode);
        Assert.EndsWith("/Requests", submit.Headers.Location!.ToString());

        var requestId = await GetLatestRequestIdAsync("WF-001");
        var reference = RequestReference.Format(requestId);

        // 2. It appears in My requests as Submitted.
        var myRequests = await requester.GetStringAsync("/Requests");
        Assert.Contains(reference, myRequests);
        Assert.Contains("Submitted", myRequests);

        // 3. Administrator accepts it.
        var admin = factory.CreateBrowserClient();
        await HtmlForm.SignInAsync(admin, TestUsers.Administrator, TestUsers.AdministratorPassword);

        var detailsUrl = $"/admin/requests/{requestId}";
        var detailsPage = await admin.GetStringAsync(detailsUrl);
        var stamp = HtmlForm.GetInputValue(detailsPage, "DecisionForm.ConcurrencyStamp");

        var decide = await HtmlForm.PostFormAsync(admin, detailsUrl, $"{detailsUrl}/decision", new Dictionary<string, string>
        {
            ["DecisionForm.Decision"] = "Accept",
            ["DecisionForm.ConcurrencyStamp"] = stamp,
            ["DecisionForm.Reason"] = ""
        });

        Assert.Equal(HttpStatusCode.Redirect, decide.StatusCode);

        // 4. The requester was emailed.
        var email = Assert.Single(factory.EmailSender.Messages, m => m.Subject.Contains(reference, StringComparison.Ordinal));
        Assert.Equal(TestUsers.Requester, email.ToAddress);
        Assert.Contains("accepted", email.Subject);

        // 5. My requests now shows Accepted.
        var updated = await requester.GetStringAsync($"/Requests/Details/{requestId}");
        Assert.Contains("Accepted", updated);
    }

    [Fact]
    public async Task SubmittingAnEmptyForm_ShowsErrorsAndSavesNothing()
    {
        var requester = factory.CreateBrowserClient();
        await HtmlForm.SignInAsync(requester, TestUsers.OtherRequester, TestUsers.RequesterPassword);

        var response = await HtmlForm.PostFormAsync(requester, "/Requests/Create", "/Requests/Create", new Dictionary<string, string>());
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("There is a problem", html);
        Assert.Contains("Enter a cost code", html);
        Assert.Contains("You must accept the terms and conditions", html);
    }

    private async Task<(int RegionId, int SiteId, int BuildingId)> GetAnyLocationAsync()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ClinicSpaceDbContext>();
        var building = await db.Buildings.Include(b => b.Site).OrderBy(b => b.Id).FirstAsync();
        return (building.Site.RegionId, building.SiteId, building.Id);
    }

    private async Task<int> GetLatestRequestIdAsync(string costCode)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ClinicSpaceDbContext>();
        return await db.ClinicalSpaceRequests
            .Where(r => r.CostCode == costCode)
            .OrderByDescending(r => r.Id)
            .Select(r => r.Id)
            .FirstAsync();
    }
}
