using System.Security.Claims;
using Foundry.Api.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace Foundry.IntegrationTest.Api;

/// <summary>The token a person reads Microcks with lives in their session on the server, and no longer than it (PRD-access A1.5, AC-05).</summary>
public sealed class BrowserSessionTicketsTest
{
    private static readonly TimeSpan Minute = TimeSpan.FromMinutes(1);

    private readonly MemoryDistributedCache storage = new(Options.Create(new MemoryDistributedCacheOptions()));
    private readonly BrowserSessionTickets tickets;

    public BrowserSessionTicketsTest() => tickets = new(storage, new EphemeralDataProtectionProvider(), TimeProvider.System);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task The_token_is_kept_in_the_session_unreadable_in_the_storage()
    {
        var (key, session) = await SignedInAsync();

        await tickets.KeepMicrocksTokenAsync(session, "claire-token", Minute);

        Assert.Equal("claire-token", await tickets.MicrocksTokenOfAsync((await tickets.RetrieveAsync(key))!.Properties, Cancellation));
        Assert.DoesNotContain("claire-token", await storage.GetStringAsync("microcks-token:" + key, Cancellation), StringComparison.Ordinal);
        Assert.DoesNotContain(key, session.Items.Values);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task The_token_goes_with_the_session_whether_the_person_or_the_provider_ends_it(bool byThePerson)
    {
        var (key, session) = await SignedInAsync();
        await tickets.KeepMicrocksTokenAsync(session, "claire-token", Minute);

        await (byThePerson ? tickets.RemoveAsync(key) : tickets.EndProviderSessionAsync("provider-session-of-claire", Cancellation));

        Assert.Null(await tickets.MicrocksTokenOfAsync(session, Cancellation));
    }

    [Fact]
    public async Task A_token_that_arrives_once_the_session_ended_is_not_kept()
    {
        var (key, session) = await SignedInAsync();
        await tickets.RemoveAsync(key);

        await tickets.KeepMicrocksTokenAsync(session, "claire-token", Minute);

        Assert.Null(await tickets.MicrocksTokenOfAsync(session, Cancellation));
    }

    [Fact]
    public async Task A_token_that_no_longer_lives_is_not_kept()
    {
        var (_, session) = await SignedInAsync();

        await tickets.KeepMicrocksTokenAsync(session, "claire-token", TimeSpan.Zero);

        Assert.Null(await tickets.MicrocksTokenOfAsync(session, Cancellation));
    }

    [Fact]
    public async Task The_token_is_never_kept_past_its_session()
    {
        var (_, session) = await SignedInAsync();
        session.ExpiresUtc = DateTimeOffset.UtcNow.AddMilliseconds(200);
        await tickets.KeepMicrocksTokenAsync(session, "claire-token", Minute);

        await Task.Delay(TimeSpan.FromMilliseconds(400), Cancellation);

        Assert.Null(await tickets.MicrocksTokenOfAsync(session, Cancellation));
    }

    [Fact]
    public async Task A_token_the_key_ring_no_longer_opens_is_none()
    {
        var (key, session) = await SignedInAsync();
        await storage.SetAsync("microcks-token:" + key, [1, 2, 3], Cancellation);

        Assert.Null(await tickets.MicrocksTokenOfAsync(session, Cancellation));
    }

    private async Task<(string Key, AuthenticationProperties Session)> SignedInAsync()
    {
        var claire = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", "claire"), new Claim(BrowserSessionTickets.ProviderSessionClaim, "provider-session-of-claire")], "test"));
        var key = await tickets.StoreAsync(new AuthenticationTicket(claire, BrowserSession.CookieScheme));
        return (key, (await tickets.RetrieveAsync(key))!.Properties);
    }
}
