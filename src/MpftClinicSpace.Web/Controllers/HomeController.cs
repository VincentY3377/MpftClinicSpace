using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MpftClinicSpace.Web.Security;
using MpftClinicSpace.Web.ViewModels;

namespace MpftClinicSpace.Web.Controllers;

[ApiExplorerSettings(IgnoreApi = true)]
public class HomeController : Controller
{
    /// <summary>Sends each user to the right starting page for their role.</summary>
    public IActionResult Index() =>
        User.IsAdministrator()
            ? RedirectToAction(nameof(AdminRequestsController.Index), "AdminRequests")
            : RedirectToAction(nameof(RequestsController.Index), "Requests");

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });

    [AllowAnonymous]
    [Route("Home/StatusCode/{code:int}")]
    public IActionResult StatusCodePage(int code) => View("StatusCode", code);
}
