using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace Shefaa.Services.Common;

/// <summary>SendGrid settings, bound from the SendGrid section (put ApiKey in user-secrets or App Service settings).</summary>
public class SendGridOptions
{
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>A sender address verified in SendGrid.</summary>
    public string FromEmail { get; set; } = string.Empty;

    public string FromName { get; set; } = "Shefaa";
}

/// <summary>
/// Sends email through the SendGrid v3 REST API (BE3-07). Like BE1's Twilio sender, it uses HttpClient and no extra
/// NuGet package. It replaces BE1's <see cref="LoggingEmailSender"/> when SendGrid:ApiKey is set, so account
/// confirmation and password reset emails go through it too.
/// </summary>
public class SendGridEmailSender(SendGridOptions options) : IEmailSender
{
    private static readonly HttpClient Http = new() { BaseAddress = new Uri("https://api.sendgrid.com") };

    /// <inheritdoc />
    public async Task SendAsync(string to, string subject, string body, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/v3/mail/send");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", options.ApiKey);
        request.Content = JsonContent.Create(new
        {
            personalizations = new[] { new { to = new[] { new { email = to } } } },
            from = new { email = options.FromEmail, name = options.FromName },
            subject,
            content = new[] { new { type = "text/plain", value = body } },
        });

        using var response = await Http.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"SendGrid returned {(int)response.StatusCode}.");
        }
    }
}
