using Microsoft.Extensions.Logging;

namespace Shefaa.Services.Common;

/// <summary>Sends transactional email. <see cref="SendGridEmailSender"/> in production (BE3-07).</summary>
public interface IEmailSender
{
    Task SendAsync(string to, string subject, string body, CancellationToken ct = default);
}

/// <summary>
/// Development sender that writes the message to the log instead of sending it.
/// Log output can include confirmation and reset links, so do not use it in production.
/// </summary>
public class LoggingEmailSender(ILogger<LoggingEmailSender> logger) : IEmailSender
{
    /// <inheritdoc />
    public Task SendAsync(string to, string subject, string body, CancellationToken ct = default)
    {
        logger.LogInformation("Email to {To}: {Subject} | {Body}", to, subject, body);
        return Task.CompletedTask;
    }
}
