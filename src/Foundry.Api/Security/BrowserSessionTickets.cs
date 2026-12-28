using System.Security.Cryptography;
using System.Text;
using Foundry.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Caching.Distributed;

namespace Foundry.Api.Security;

/// <summary>
/// The sessions of the browser kept by Foundry (PRD-access A1.5): the ticket (the person and the tokens of the provider)
/// stays in the storage every replica shares, protected by the key ring; the session cookie carries only the random id
/// that names it. Signing out removes it, so that a cookie kept afterwards opens nothing. The token its person reads Microcks
/// with is kept beside it, protected the same way, and removed with it.
/// </summary>
internal sealed class BrowserSessionTickets(
    [FromKeyedServices(BrowserSessionModule.Sessions)] IDistributedCache sessions, IDataProtectionProvider protection, TimeProvider clock) : ITicketStore
{
    /// <summary>The claim of the ID token that names the session at the provider (OpenID Connect Back-Channel Logout).</summary>
    public const string ProviderSessionClaim = "sid";

    /// <summary>The key of the session among what is said of it during a request: never kept with it.</summary>
    private const string KeyParameter = ".foundry.ticket-key";

    private readonly IDataProtector protector = protection.CreateProtector("Foundry.BrowserSession.Ticket");

    public async Task<string> StoreAsync(AuthenticationTicket ticket)
    {
        var key = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));
        await RenewAsync(key, ticket);
        return key;
    }

    public async Task RenewAsync(string key, AuthenticationTicket ticket)
    {
        ArgumentNullException.ThrowIfNull(ticket);
        var until = new DistributedCacheEntryOptions { AbsoluteExpiration = ticket.Properties.ExpiresUtc ?? clock.GetUtcNow() + BrowserSession.IdleSession };
        await sessions.SetAsync(key, protector.Protect(TicketSerializer.Default.Serialize(ticket)), until);
        // The provider names the session it ended by its own sid (back-channel logout): kept beside it, until the same end. Only
        // the provider of the instance is heard there: a sid of a partner's is never kept, it could be one of the instance's.
        if (PartnerSession.CompanyOf(ticket.Properties) is null && ticket.Principal.FindFirst(ProviderSessionClaim)?.Value is { Length: > 0 } providerSession)
        {
            await sessions.SetAsync(ProviderSessionKey(providerSession), Encoding.UTF8.GetBytes(key), until);
        }
    }

    /// <summary>Removes the session the provider names by its <c>sid</c>, and what names it; nothing when none is kept.</summary>
    public async Task EndProviderSessionAsync(string providerSession, CancellationToken cancellation)
    {
        var name = ProviderSessionKey(providerSession);
        if (await sessions.GetAsync(name, cancellation) is { } key)
        {
            await RemoveAsync(Encoding.UTF8.GetString(key));
        }

        await sessions.RemoveAsync(name, cancellation);
    }

    public async Task<AuthenticationTicket?> RetrieveAsync(string key)
    {
        var stored = await sessions.GetAsync(key);
        if (stored is null)
        {
            return null;
        }

        try
        {
            var ticket = TicketSerializer.Default.Deserialize(protector.Unprotect(stored));
            ticket?.Properties.SetParameter(KeyParameter, key);
            return ticket;
        }
        catch (CryptographicException)
        {
            // A ticket the key ring no longer opens is no session.
            return null;
        }
    }

    public async Task RemoveAsync(string key)
    {
        await sessions.RemoveAsync(key);
        await sessions.RemoveAsync(MicrocksTokenKey(key));
    }

    /// <summary>The token the person of <paramref name="session"/> reads Microcks with; none when none is kept, or when it can no longer be read.</summary>
    public async Task<string?> MicrocksTokenOfAsync(AuthenticationProperties session, CancellationToken cancellation)
    {
        try
        {
            return await sessions.GetAsync(MicrocksTokenKey(KeyOf(session)), cancellation) is { } kept ? Encoding.UTF8.GetString(protector.Unprotect(kept)) : null;
        }
        catch (CryptographicException)
        {
            return null;
        }
    }

    /// <summary>
    /// Keeps that token for <paramref name="time"/>, never past the session, and not at all when the session ended meanwhile: a request
    /// that gives up does not stop this half-way.
    /// </summary>
    public async Task KeepMicrocksTokenAsync(AuthenticationProperties session, string token, TimeSpan time)
    {
        if (time <= TimeSpan.Zero)
        {
            return;
        }

        var key = KeyOf(session);
        var expires = clock.GetUtcNow() + time;
        var until = new DistributedCacheEntryOptions { AbsoluteExpiration = session.ExpiresUtc < expires ? session.ExpiresUtc : expires };
        await sessions.SetAsync(MicrocksTokenKey(key), protector.Protect(Encoding.UTF8.GetBytes(token)), until);
        if (await sessions.GetAsync(key) is null)
        {
            await sessions.RemoveAsync(MicrocksTokenKey(key));
        }
    }

    /// <summary>
    /// Takes the logout token <paramref name="id"/> (its <c>jti</c>) for good: false when it was already taken, so that a
    /// token replayed is refused. Remembered until <paramref name="until"/>, past which the token is too old anyway.
    /// </summary>
    public async Task<bool> TakeLogoutTokenAsync(string id, DateTimeOffset until, CancellationToken cancellation)
    {
        var name = "logout-token:" + id;
        if (await sessions.GetAsync(name, cancellation) is not null)
        {
            return false;
        }

        await sessions.SetAsync(name, [1], new DistributedCacheEntryOptions { AbsoluteExpiration = until }, cancellation);
        return true;
    }

    /// <summary>A name a session key (64 hex characters) never takes.</summary>
    private static string MicrocksTokenKey(string session) => "microcks-token:" + session;

    private static string KeyOf(AuthenticationProperties session) =>
        session.GetParameter<string>(KeyParameter) ?? throw new InvalidOperationException("the session was not read from its storage");

    /// <summary>A name a session key (64 hex characters) never takes.</summary>
    private static string ProviderSessionKey(string providerSession) => "provider-session:" + providerSession;
}
