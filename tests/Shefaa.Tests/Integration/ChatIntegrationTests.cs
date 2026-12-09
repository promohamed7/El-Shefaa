using Microsoft.EntityFrameworkCore;
using Shefaa.Core.Enums;
using Shefaa.Services.Common;
using Shefaa.Services.Contracts;
using Xunit;

namespace Shefaa.Tests.Integration;

public class ChatIntegrationTests : IDisposable
{
    private readonly TestDb _t = new();

    public ChatIntegrationTests()
    {
        _t.SeedCatalog();
        _t.AddUserAsync("donor", "Test Donor").GetAwaiter().GetResult();
        _t.AddUserAsync("seeker", "Seeker One").GetAwaiter().GetResult();
        _t.AddUserAsync("outsider", "Outsider").GetAwaiter().GetResult();
    }

    public void Dispose() => _t.Dispose();

    private async Task<(int ThreadId, int RequestId)> OpenChatAsync()
    {
        var listing = await _t.AddListingAsync("donor");
        var requests = _t.Requests();
        var request = await requests.CreateAsync("seeker", listing.Id, new CreateRequestInput(1, null, null));
        var accepted = await requests.AcceptAsync("donor", request.Id);
        return (accepted.ChatThreadId, request.Id);
    }

    [Fact]
    public async Task SeekerAndDonor_CanBothEnterAndTalk()
    {
        var (thread, _) = await OpenChatAsync();
        var chat = _t.Chat();

        Assert.True(await chat.CanAccessAsync("seeker", thread));
        Assert.True(await chat.CanAccessAsync("donor", thread));

        var first = await chat.SendAsync("seeker", thread, "Hello, is it still available?");
        await chat.SendAsync("donor", thread, "Yes it is.");

        Assert.Equal("Seeker One", first.SenderName);
        var history = await chat.GetMessagesAsync("donor", thread, null, 50);
        Assert.Equal(["Hello, is it still available?", "Yes it is."], history.Select(m => m.Content));
        Assert.Equal(["Seeker One", "Test Donor"], history.Select(m => m.SenderName));
    }

    [Fact]
    public async Task AnOutsider_CannotEnterReadOrSend()
    {
        var (thread, _) = await OpenChatAsync();
        var chat = _t.Chat();

        Assert.False(await chat.CanAccessAsync("outsider", thread));
        await Assert.ThrowsAsync<NotFoundException>(() => chat.GetMessagesAsync("outsider", thread, null, 50));
        await Assert.ThrowsAsync<NotFoundException>(() => chat.SendAsync("outsider", thread, "hi"));
    }

    [Fact]
    public async Task AThreadThatDoesNotExist_IsNotFound()
    {
        var chat = _t.Chat();

        Assert.False(await chat.CanAccessAsync("seeker", 99999));
        await Assert.ThrowsAsync<NotFoundException>(() => chat.SendAsync("seeker", 99999, "hi"));
    }

    [Fact]
    public async Task TheChat_IsOnlyUsableWhileTheRequestIsAccepted()
    {
        var (thread, requestId) = await OpenChatAsync();
        var request = await _t.Db.DonationRequests.SingleAsync(r => r.Id == requestId);
        request.Status = RequestStatus.Withdrawn;
        await _t.Db.SaveChangesAsync();

        Assert.False(await _t.Chat().CanAccessAsync("seeker", thread));
    }

    [Fact]
    public async Task EmptyOrTooLongMessages_AreRejected()
    {
        var (thread, _) = await OpenChatAsync();
        var chat = _t.Chat();

        await Assert.ThrowsAsync<BusinessRuleException>(() => chat.SendAsync("seeker", thread, "   "));
        await Assert.ThrowsAsync<BusinessRuleException>(() => chat.SendAsync("seeker", thread, new string('x', 2001)));
        var longest = await chat.SendAsync("seeker", thread, new string('x', 2000));
        Assert.Equal(2000, longest.Content.Length);
    }

    [Fact]
    public async Task HtmlInAMessage_IsStripped()
    {
        var (thread, _) = await OpenChatAsync();

        var message = await _t.Chat().SendAsync("seeker", thread, "<b>hello</b> <script>alert(1)</script>");

        Assert.DoesNotContain("<", message.Content);
    }

    [Fact]
    public async Task History_IsPagedBackwards_OldestFirstInEachPage()
    {
        var (thread, _) = await OpenChatAsync();
        var chat = _t.Chat();
        var sent = new List<ChatMessageDto>();
        for (var i = 1; i <= 5; i++) sent.Add(await chat.SendAsync("seeker", thread, $"m{i}"));

        var lastTwo = await chat.GetMessagesAsync("donor", thread, null, 2);
        Assert.Equal(["m4", "m5"], lastTwo.Select(m => m.Content));

        var before = await chat.GetMessagesAsync("donor", thread, lastTwo[0].Id, 2);
        Assert.Equal(["m2", "m3"], before.Select(m => m.Content));
    }

    [Fact]
    public async Task MyThreads_ShowTheOtherPersonAndTheMedicine()
    {
        var (thread, _) = await OpenChatAsync();
        var chat = _t.Chat();

        var forSeeker = Assert.Single(await chat.ListMyThreadsAsync("seeker"));
        var forDonor = Assert.Single(await chat.ListMyThreadsAsync("donor"));

        Assert.Equal(thread, forSeeker.ThreadId);
        Assert.Equal("Test Donor", forSeeker.OtherPartyName);
        Assert.Equal("Seeker One", forDonor.OtherPartyName);
        Assert.Equal("Panadol", forSeeker.ItemName);
        Assert.Empty(await chat.ListMyThreadsAsync("outsider"));
    }
}