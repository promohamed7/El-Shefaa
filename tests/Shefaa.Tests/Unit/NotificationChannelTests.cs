using Xunit;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Shefaa.Core.Entities;
using Shefaa.Core.Enums;
using Shefaa.Services.Common;
using Shefaa.Services.Contracts;
using Shefaa.Services.Notifications;

namespace Shefaa.Tests.Unit;

/// <summary>BE3-07: which channels a notification goes through, and that one failing channel does not stop the others.</summary>
public class NotificationChannelTests
{
    private static readonly NotificationDto Saved = new(1, NotificationType.General, "t", "b", null, false, DateTime.UtcNow);

    private static UserManager<ApplicationUser> UsersWith(ApplicationUser user)
    {
        var users = Substitute.For<UserManager<ApplicationUser>>(
            Substitute.For<IUserStore<ApplicationUser>>(), null, null, null, null, null, null, null, null);
        users.FindByIdAsync(user.Id).Returns(user);
        return users;
    }

    [Fact]
    public void Sms_OnlyForUrgent_Email_ForUrgentOrImportantTypes()
    {
        var sms = new SmsChannel(null!, null!);
        var email = new EmailChannel(null!, null!, new NotificationOptions());

        var general = new NotificationMessage("u", NotificationType.General, "t", "b");
        var answered = general with { Type = NotificationType.ConsultationAnswered };
        var urgent = general with { Urgent = true };

        Assert.Equal((false, false), (sms.AppliesTo(general), email.AppliesTo(general)));
        Assert.Equal((false, true), (sms.AppliesTo(answered), email.AppliesTo(answered)));
        Assert.Equal((true, true), (sms.AppliesTo(urgent), email.AppliesTo(urgent)));
        Assert.True(new InAppChannel(new NullNotificationPusher()).AppliesTo(general));
    }

    [Fact]
    public async Task Email_SkipsUnconfirmedAddress_AndAddsLink()
    {
        var sender = Substitute.For<IEmailSender>();
        var confirmed = new ApplicationUser { Id = "a", Email = "a@example.com", EmailConfirmed = true };
        var message = new NotificationMessage("a", NotificationType.SessionBooked, "Booked", "See you", "/consultations/1");

        await new EmailChannel(UsersWith(confirmed), sender, new NotificationOptions { AppBaseUrl = "https://shefaa.app/" })
            .SendAsync(message, Saved);
        await new EmailChannel(UsersWith(new ApplicationUser { Id = "a", Email = "a@example.com" }), sender, new NotificationOptions())
            .SendAsync(message, Saved);

        await sender.Received(1).SendAsync("a@example.com", "Shefaa: Booked", Arg.Is<string>(b => b.EndsWith("https://shefaa.app/consultations/1")), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Sms_OnlyToConfirmedPhone()
    {
        var sms = Substitute.For<ISmsSender>();
        var user = new ApplicationUser { Id = "a", PhoneNumber = "+201000000000", PhoneNumberConfirmed = false };

        await new SmsChannel(UsersWith(user), sms).SendAsync(new NotificationMessage("a", NotificationType.BloodRequestNearby, "t", "b", Urgent: true), Saved);

        await sms.DidNotReceiveWithAnyArgs().SendAsync(default!, default!, default);
    }

    [Fact]
    public async Task Dispatcher_FailingChannel_DoesNotStopOthers()
    {
        var broken = Substitute.For<INotificationChannel>();
        broken.AppliesTo(Arg.Any<NotificationMessage>()).Returns(true);
        broken.SendAsync(default!, default!, default).ReturnsForAnyArgs(Task.FromException(new InvalidOperationException("down")));
        var working = Substitute.For<INotificationChannel>();
        working.AppliesTo(Arg.Any<NotificationMessage>()).Returns(true);
        var skipped = Substitute.For<INotificationChannel>();
        skipped.AppliesTo(Arg.Any<NotificationMessage>()).Returns(false);

        var message = new NotificationMessage("u", NotificationType.General, "t", "b");
        await new NotificationDispatcher([broken, working, skipped], NullLogger<NotificationDispatcher>.Instance).DispatchAsync(message, Saved);

        await working.Received(1).SendAsync(message, Saved, Arg.Any<CancellationToken>());
        await skipped.DidNotReceiveWithAnyArgs().SendAsync(default!, default!, default);
    }
}
