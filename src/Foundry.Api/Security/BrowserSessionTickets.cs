using System.Security.Cryptography;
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
    private readonly IDataProtector protector = protection.CreateProtector("Foundry.BrowserSession.Ticket");

    public async Task<string> StoreAsync(AuthenticationTicket ticket)
    {
        var key = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));
        await RenewAsync(key, ticket);
        return key;
    }

    public Task RenewAsync(string key, AuthenticationTicket ticket)
    {
        ArgumentNullException.ThrowIfNull(ticket);
        var end = ticket.Properties.ExpiresUtc ?? clock.GetUtcNow() + BrowserSession.IdleSession;
        return sessions.SetAsync(key, protector.Protect(TicketSerializer.Default.Serialize(ticket)), new DistributedCacheEntryOptions { AbsoluteExpiration = end });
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
}
