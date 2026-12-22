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
/// that names it. Signing out removes it, so that a cookie kept afterwards opens nothing.
/// </summary>
internal sealed class BrowserSessionTickets(
    [FromKeyedServices(BrowserSessionModule.Sessions)] IDistributedCache sessions, IDataProtectionProvider protection, TimeProvider clock) : ITicketStore
{
    /// <summary>The claim of the ID token that names the session at the provider (OpenID Connect Back-Channel Logout).</summary>
    public const string ProviderSessionClaim = "sid";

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
            await sessions.RemoveAsync(Encoding.UTF8.GetString(key), cancellation);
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
            return TicketSerializer.Default.Deserialize(protector.Unprotect(stored));
        }
        catch (CryptographicException)
        {
            // A ticket the key ring no longer opens is no session.
            return null;
        }
    }

    public Task RemoveAsync(string key) => sessions.RemoveAsync(key);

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
    private static string ProviderSessionKey(string providerSession) => "provider-session:" + providerSession;
}
