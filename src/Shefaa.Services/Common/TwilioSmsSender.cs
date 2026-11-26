using System.Net.Http.Headers;
using System.Text;

namespace Shefaa.Services.Common;

/// <summary>Twilio settings, bound from the Twilio section (set AccountSid, AuthToken and FromNumber in user-secrets).</summary>
public class TwilioOptions
{
    public string AccountSid { get; set; } = string.Empty;

    public string AuthToken { get; set; } = string.Empty;

    /// <summary>The Twilio number that sends the SMS, in E.164 format.</summary>
    public string FromNumber { get; set; } = string.Empty;
}

/// <summary>Sends SMS through the Twilio REST API (BE1-14). Uses no extra NuGet package.</summary>
public class TwilioSmsSender(TwilioOptions options) : ISmsSender
{
    private static readonly HttpClient Http = new() { BaseAddress = new Uri("https://api.twilio.com") };

    /// <inheritdoc />
    public async Task SendAsync(string toPhoneNumber, string message, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/2010-04-01/Accounts/{options.AccountSid}/Messages.json");

        var credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{options.AccountSid}:{options.AuthToken}"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", credentials);

        request.Content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["To"] = toPhoneNumber,
            ["From"] = options.FromNumber,
            ["Body"] = message,
        });

        using var response = await Http.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
        {
            throw new BusinessRuleException("Could not send the verification SMS. Try again later.");
        }
    }
}
