using Xunit;
using Shefaa.Core.Enums;
using Shefaa.Services.Common;
using Shefaa.Services.Contracts;

namespace Shefaa.Tests.Integration;

/// <summary>BE3-04, BE3-05: slots, booking, cancellation, completion and the session chat.</summary>
public class SessionIntegrationTests : IDisposable
{
    private readonly TestDb _t = new();

    public SessionIntegrationTests()
    {
        _t.AddUserAsync("patient", "Patient").GetAwaiter().GetResult();
        _t.AddUserAsync("other", "Other patient").GetAwaiter().GetResult();
        _t.AddDoctorAsync("doc").GetAwaiter().GetResult();
    }

    private DateTime Tomorrow => _t.Clock.GetUtcNow().UtcDateTime.AddDays(1);

    private static BookSessionRequest Booking => new("Check-up", "Follow-up on blood pressure", null, true);

    [Fact]
    public async Task CreateSlot_RejectsPastAndOverlap()
    {
        var sessions = _t.Sessions();
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            sessions.CreateSlotAsync("doc", new CreateSlotRequest(_t.Clock.GetUtcNow().UtcDateTime.AddHours(-1), 30)));

        await sessions.CreateSlotAsync("doc", new CreateSlotRequest(Tomorrow, 30));
        await Assert.ThrowsAsync<ConflictException>(() =>
            sessions.CreateSlotAsync("doc", new CreateSlotRequest(Tomorrow.AddMinutes(15), 30)));
    }

    [Fact]
    public async Task Book_HoldsSlot_OpensChat_NotifiesDoctor_AndBlocksSecondBooking()
    {
        var slot = await _t.Sessions().CreateSlotAsync("doc", new CreateSlotRequest(Tomorrow, 30));

        var booked = await _t.Sessions().BookAsync("patient", slot.Id, Booking);
        _t.Fresh();

        var session = await _t.Consultations().GetMineAsync("patient", booked.ConsultationId);
        Assert.Equal(ConsultationStatus.Booked, session.Status);
        Assert.NotNull(session.ThreadId);
        Assert.Contains(_t.Sent, m => m.UserId == "doc" && m.Type == NotificationType.SessionBooked);
        Assert.Empty(await _t.Sessions().ListAvailableAsync("doc", null));

        await Assert.ThrowsAsync<ConflictException>(() => _t.Sessions().BookAsync("other", slot.Id, Booking));
    }

    [Fact]
    public async Task SessionChat_OnlyPatientAndDoctor_ReadOnlyAfterCompletion()
    {
        var slot = await _t.Sessions().CreateSlotAsync("doc", new CreateSlotRequest(Tomorrow, 30));
        var booked = await _t.Sessions().BookAsync("patient", slot.Id, Booking);
        var threadId = (await _t.Consultations().GetMineAsync("patient", booked.ConsultationId)).ThreadId!.Value;
        var chat = _t.Chat();

        Assert.True(await chat.CanAccessAsync("patient", threadId));
        Assert.True(await chat.CanAccessAsync("doc", threadId));
        Assert.False(await chat.CanAccessAsync("other", threadId));
        await chat.SendAsync("patient", threadId, "Hello doctor");

        await _t.Sessions().CompleteAsync("doc", booked.ConsultationId, "Keep the medication, check again in a month.");
        _t.Fresh();

        Assert.True(await chat.CanAccessAsync("patient", threadId));
        await Assert.ThrowsAsync<BusinessRuleException>(() => chat.SendAsync("patient", threadId, "One more question"));
        Assert.Contains(_t.Sent, m => m.UserId == "patient" && m.Type == NotificationType.SessionCompleted);
    }

    [Fact]
    public async Task Cancel_FreesSlot_AndNotifiesOtherSide()
    {
        var slot = await _t.Sessions().CreateSlotAsync("doc", new CreateSlotRequest(Tomorrow, 30));
        var booked = await _t.Sessions().BookAsync("patient", slot.Id, Booking);

        await _t.Sessions().CancelAsync("patient", booked.ConsultationId);
        _t.Fresh();

        Assert.Single(await _t.Sessions().ListAvailableAsync("doc", null));
        Assert.Contains(_t.Sent, m => m.UserId == "doc" && m.Type == NotificationType.SessionCancelled);
        await _t.Sessions().BookAsync("other", slot.Id, Booking);
    }

    [Fact]
    public async Task Book_OwnSlot_IsRejected()
    {
        var slot = await _t.Sessions().CreateSlotAsync("doc", new CreateSlotRequest(Tomorrow, 30));

        await Assert.ThrowsAsync<BusinessRuleException>(() => _t.Sessions().BookAsync("doc", slot.Id, Booking));
    }

    public void Dispose() => _t.Dispose();
}
