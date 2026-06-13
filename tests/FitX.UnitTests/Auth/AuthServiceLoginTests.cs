using FitX.UnitTests.Helpers;
using FluentAssertions;
using Xunit;

namespace FitX.UnitTests.Auth;

/// <summary>
/// Login-path coverage for <see cref="FitX.Infrastructure.Identity.AuthService"/>.
/// These exercise the lockout state-machine added in Stage 2 — easy to break by
/// accident during a refactor, painful in production if you do.
/// </summary>
public class AuthServiceLoginTests
{
    [Fact]
    public async Task Login_with_correct_credentials_returns_AuthResponse_and_stamps_LastLogin()
    {
        using var host = new TestHost();
        var user = await host.SeedActiveUserAsync(rawPassword: "Secret#12345");

        var r = await host.Auth.LoginAsync(host.MakeLoginRequest(user.Email!, "Secret#12345"), ip: "127.0.0.1");

        r.Succeeded.Should().BeTrue();
        r.Data.Should().NotBeNull();
        r.Data!.AccessToken.Should().NotBeNullOrWhiteSpace();
        r.Data.RefreshToken.Should().NotBeNullOrWhiteSpace();

        var dbUser = await host.Db.Users.FindAsync(user.Id);
        dbUser!.FailedLoginCount.Should().Be(0, "successful login resets the counter");
        dbUser.LockoutUntil.Should().BeNull("successful login clears any lockout");
        dbUser.LastLoginAt.Should().NotBeNull();
        dbUser.LastLoginIp.Should().Be("127.0.0.1");
    }

    [Fact]
    public async Task Login_with_wrong_password_returns_generic_error_and_increments_failure_counter()
    {
        using var host = new TestHost();
        var user = await host.SeedActiveUserAsync(rawPassword: "Secret#12345");

        var r = await host.Auth.LoginAsync(host.MakeLoginRequest(user.Email!, "wrong-password"), ip: "127.0.0.1");

        r.Succeeded.Should().BeFalse();
        r.Error.Should().Be("Invalid credentials",
            "the message must NOT confirm the user exists — that's an enumeration leak");

        var dbUser = await host.Db.Users.FindAsync(user.Id);
        dbUser!.FailedLoginCount.Should().Be(1);
    }

    [Fact]
    public async Task Login_with_unknown_account_returns_same_generic_error()
    {
        using var host = new TestHost();
        await host.SeedActiveUserAsync();

        var r = await host.Auth.LoginAsync(host.MakeLoginRequest("ghost@nowhere.local", "anything"), ip: null);

        r.Succeeded.Should().BeFalse();
        r.Error.Should().Be("Invalid credentials",
            "same message as wrong-password so an attacker can't tell which half is wrong");
    }

    [Fact]
    public async Task Login_five_consecutive_failures_locks_the_account_for_fifteen_minutes()
    {
        using var host = new TestHost();
        var user = await host.SeedActiveUserAsync(rawPassword: "Secret#12345");

        for (var i = 1; i <= 4; i++)
        {
            var r = await host.Auth.LoginAsync(host.MakeLoginRequest(user.Email!, "nope"), ip: "10.0.0.1");
            r.Succeeded.Should().BeFalse();
            r.Error.Should().Be("Invalid credentials", $"attempt #{i} should still report generic error");
        }

        var fifth = await host.Auth.LoginAsync(host.MakeLoginRequest(user.Email!, "nope"), ip: "10.0.0.1");
        fifth.Succeeded.Should().BeFalse();
        fifth.Error.Should().Contain("locked").And.Contain("minute");

        var dbUser = await host.Db.Users.FindAsync(user.Id);
        dbUser!.LockoutUntil.Should().NotBeNull();
        dbUser.LockoutUntil!.Value.Should().BeAfter(DateTime.UtcNow.AddMinutes(14),
            "lockout window must be ≈ 15 minutes");
        dbUser.LockoutUntil.Value.Should().BeBefore(DateTime.UtcNow.AddMinutes(16));
    }

    [Fact]
    public async Task Login_while_locked_returns_locked_error_even_with_correct_password()
    {
        using var host = new TestHost();
        var user = await host.SeedActiveUserAsync(rawPassword: "Secret#12345");

        // Pre-lock the account by hand — simulates "already in lockout window".
        user.LockoutUntil = DateTime.UtcNow.AddMinutes(10);
        await host.Db.SaveChangesAsync();

        var r = await host.Auth.LoginAsync(host.MakeLoginRequest(user.Email!, "Secret#12345"), ip: null);

        r.Succeeded.Should().BeFalse();
        r.Error.Should().Contain("locked");
    }

    [Fact]
    public async Task Login_after_lockout_window_passes_succeeds_and_resets_state()
    {
        using var host = new TestHost();
        var user = await host.SeedActiveUserAsync(rawPassword: "Secret#12345");

        // Expired lockout — set "1 minute ago" and a residual failure count.
        user.LockoutUntil = DateTime.UtcNow.AddMinutes(-1);
        user.FailedLoginCount = 4;
        await host.Db.SaveChangesAsync();

        var r = await host.Auth.LoginAsync(host.MakeLoginRequest(user.Email!, "Secret#12345"), ip: "1.2.3.4");

        r.Succeeded.Should().BeTrue("the lockout has expired, the correct password should now work");

        var dbUser = await host.Db.Users.FindAsync(user.Id);
        dbUser!.FailedLoginCount.Should().Be(0);
        dbUser.LockoutUntil.Should().BeNull();
        dbUser.LastLoginIp.Should().Be("1.2.3.4");
    }

    [Fact]
    public async Task Login_for_inactive_user_returns_pending_approval_message()
    {
        using var host = new TestHost();
        await host.SeedActiveUserAsync(isActive: false, rawPassword: "Secret#12345");

        var r = await host.Auth.LoginAsync(host.MakeLoginRequest("alice@test.local", "Secret#12345"), ip: null);

        r.Succeeded.Should().BeFalse();
        r.Error.Should().Contain("pending approval",
            "an admin still has to flip IsActive=true before login is allowed");
    }
}
