using Microsoft.AspNetCore.Mvc.Rendering;

namespace MpftClinicSpace.Web.Infrastructure;

public static class HtmlHelperExtensions
{
    /// <summary>Returns the CSS class for a form group whose field has a validation error.</summary>
    public static string ErrorClassFor(this IHtmlHelper html, string key) =>
        html.ViewData.ModelState.TryGetValue(key, out var entry) && entry.Errors.Count > 0
            ? "form-group--error"
            : string.Empty;
}
