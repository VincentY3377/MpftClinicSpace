using System.Net;
using System.Text.RegularExpressions;

namespace MpftClinicSpace.Tests.Integration;

/// <summary>Small helpers for driving the MVC pages over HTTP.</summary>
public static partial class HtmlForm
{
    public const string AntiforgeryFieldName = "__RequestVerificationToken";

    /// <summary>Reads the value of the first input with the given name from an HTML page.</summary>
    public static string GetInputValue(string html, string name)
    {
        foreach (Match input in InputTagRegex().Matches(html))
        {
            var tag = input.Value;
            if (tag.Contains($"name=\"{name}\"", StringComparison.Ordinal))
            {
                var value = ValueAttributeRegex().Match(tag);
                if (value.Success)
                {
                    return WebUtility.HtmlDecode(value.Groups[1].Value);
                }
            }
        }

        throw new InvalidOperationException($"No input named '{name}' was found on the page.");
    }

    public static async Task<HttpResponseMessage> PostFormAsync(
        HttpClient client, string pageUrl, string postUrl, IDictionary<string, string> fields)
    {
        var page = await client.GetStringAsync(pageUrl);
        var values = new Dictionary<string, string>(fields)
        {
            [AntiforgeryFieldName] = GetInputValue(page, AntiforgeryFieldName)
        };

        return await client.PostAsync(postUrl, new FormUrlEncodedContent(values));
    }

    public static async Task SignInAsync(HttpClient client, string username, string password)
    {
        var response = await PostFormAsync(client, "/Account/Login", "/Account/Login", new Dictionary<string, string>
        {
            ["Username"] = username,
            ["Password"] = password
        });

        if (response.StatusCode != HttpStatusCode.Redirect)
        {
            throw new InvalidOperationException($"Sign-in as {username} failed with status {response.StatusCode}.");
        }
    }

    [GeneratedRegex("<input[^>]*>", RegexOptions.IgnoreCase)]
    private static partial Regex InputTagRegex();

    [GeneratedRegex("value=\"([^\"]*)\"", RegexOptions.IgnoreCase)]
    private static partial Regex ValueAttributeRegex();
}
