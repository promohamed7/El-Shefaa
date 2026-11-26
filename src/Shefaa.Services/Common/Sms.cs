using Microsoft.Extensions.Logging;

namespace Shefaa.Services.Common;

/// <summary>Sends SMS messages (BE1-14).</summary>
public interface ISmsSender
{
    Task SendAsync(string toPhoneNumber, string message, CancellationToken ct = default);
}

/// <summary>
/// Used when Twilio is not configured (local development). It writes the message to the log instead of sending it.
/// Never configure an empty Twilio:AccountSid in production, because the codes would be written to the logs.
/// </summary>
public class LoggingSmsSender(ILogger<LoggingSmsSender> logger) : ISmsSender
{
    /// <inheritdoc />
    public Task SendAsync(string toPhoneNumber, string message, CancellationToken ct = default)
    {
        logger.LogWarning("SMS not sent (Twilio not configured). To: {Phone}. Message: {Message}", toPhoneNumber, message);
        return Task.CompletedTask;
    }
}
