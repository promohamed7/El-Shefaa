using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NSubstitute;
using Shefaa.Core.Constants;
using Shefaa.Core.Entities;
using Shefaa.Core.Enums;
using Shefaa.Data;
using Shefaa.Services.Auth;
using Shefaa.Services.Common;
using Shefaa.Services.Contracts;
using Xunit;

namespace Shefaa.Tests.Integration;

/// <summary>Google sign-in on a real UserManager and SQLite; Google itself is replaced by a fixed answer.</summary>
public class GoogleLoginTests : IAsyncLifetime
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly IGoogleTokenValidator _google = Substitute.For<IGoogleTokenValidator>();
    private ServiceProvider _services = null!;
    private AsyncServiceScope _scope;

    private UserManager<ApplicationUser> Users => _scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

    private ShefaaDbContext Db => _scope.ServiceProvider.GetRequiredService<ShefaaDbContext>();

    public async Task InitializeAsync()
    {
        await _connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ShefaaDbContext>().UseSqlite(_connection).Options;
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddScoped<ShefaaDbContext>(_ => new TestDbContext(options));
        services.AddIdentityCore<ApplicationUser>().AddRoles<IdentityRole>().AddEntityFrameworkStores<ShefaaDbContext>();
        _services = services.BuildServiceProvider();
        _scope = _services.CreateAsyncScope();

        await Db.Database.EnsureCreatedAsync();
        await _scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>().CreateAsync(new IdentityRole(Roles.DonorSeeker));
    }

    public async Task DisposeAsync()
    {
        await _scope.DisposeAsync();
        await _services.DisposeAsync();
        await _connection.DisposeAsync();
    }

    private AuthService Auth() => new(
        Users,
        new TokenService(Options.Create(Jwt)),
        Substitute.For<IEmailSender>(),
        Options.Create(Jwt),
        _google);

    private static readonly JwtOptions Jwt = new()
    {
        Issuer = "test",
        Audience = "test",
        Key = "a-very-long-development-signing-key-for-tests-0123456789",
    };

    private void GoogleSays(string subject, string email, bool verified = true, string? name = "Mona Adel") =>
        _google.ValidateAsync("token", Arg.Any<CancellationToken>())
            .Returns(new GoogleIdentity(subject, email, verified, name));

    [Fact]
    public async Task First_sign_in_creates_a_confirmed_donor_seeker_and_later_ones_reuse_it()
    {
        GoogleSays("g-1", "mona@gmail.com");

        var first = await Auth().GoogleLoginAsync(new GoogleLoginRequest("token"));
        var again = await Auth().GoogleLoginAsync(new GoogleLoginRequest("token"));

        Assert.False(string.IsNullOrEmpty(first.AccessToken));
        Assert.False(string.IsNullOrEmpty(again.AccessToken));
        var user = Assert.Single(await Db.Users.ToListAsync());
        Assert.True(user.EmailConfirmed);
        Assert.Equal("Mona Adel", user.FullName);
        Assert.Equal([Roles.DonorSeeker], await Users.GetRolesAsync(user));
    }

    [Fact]
    public async Task An_email_account_with_the_same_address_is_joined_and_confirmed()
    {
        var existing = new ApplicationUser { UserName = "mona@gmail.com", Email = "mona@gmail.com", FullName = "Mona" };
        await Users.CreateAsync(existing, "Passw0rd!x");
        GoogleSays("g-2", "mona@gmail.com");

        await Auth().GoogleLoginAsync(new GoogleLoginRequest("token"));

        var user = Assert.Single(await Db.Users.ToListAsync());
        Assert.Equal(existing.Id, user.Id);
        Assert.True(user.EmailConfirmed);
        Assert.NotNull(await Users.FindByLoginAsync("Google", "g-2"));
    }

    [Fact]
    public async Task An_unconfirmed_google_email_is_refused()
    {
        GoogleSays("g-3", "someone@example.com", verified: false);

        await Assert.ThrowsAsync<ForbiddenException>(() => Auth().GoogleLoginAsync(new GoogleLoginRequest("token")));
        Assert.Empty(await Db.Users.ToListAsync());
    }

    [Fact]
    public async Task A_blocked_account_cannot_sign_in_with_google()
    {
        GoogleSays("g-4", "blocked@gmail.com");
        await Auth().GoogleLoginAsync(new GoogleLoginRequest("token"));
        var user = await Db.Users.SingleAsync();
        user.AccountStatus = AccountStatus.Blocked;
        await Db.SaveChangesAsync();

        await Assert.ThrowsAsync<ForbiddenException>(() => Auth().GoogleLoginAsync(new GoogleLoginRequest("token")));
    }

    [Fact]
    public async Task Without_a_client_id_google_sign_in_is_off()
    {
        var validator = new GoogleTokenValidator(new GoogleOptions());

        await Assert.ThrowsAsync<BusinessRuleException>(() => validator.ValidateAsync("anything"));
    }
}
