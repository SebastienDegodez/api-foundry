using System.Security.Claims;
using Foundry.Application.Access;
using Foundry.Application.Shared;
using Foundry.Domain.Access;

namespace Foundry.Infrastructure.Security;

/// <summary>
/// The person who signed in to the web page, from the claims of their identity (A6.1): the identifier their provider gives them, never
/// their name, which can change; their groups and their verified address, as <see cref="ClaimsUserAuthorization"/> reads them.
/// <paramref name="readAt"/> tells when the identity was read, none for one that does not come from the web page.
/// </summary>
internal sealed class PersonSignedIn(Func<ClaimsPrincipal> currentUser, Func<DateTimeOffset?> readAt, IUserAuthorization authorization, TimeProvider clock) : IPersonSignedIn
{
    public PersonReading? Read()
    {
        var user = currentUser();
        return IsThePersonThemselves(user) && IssuerOf(user) is { Length: > 0 } issuer && user.FindFirst("sub")?.Value is { Length: > 0 } subject && user.Identity?.Name is { } login && !string.IsNullOrWhiteSpace(login) && readAt() is { } read
            ? new PersonReading(
                new IdentifiedPerson(new PersonId(issuer, subject), new PersonStanding(login, ClaimsUserAuthorization.HoldersOf(user))), NotLater(read))
            : null;
    }

    /// <summary>
    /// Who gave the identifier: the issuer of the identity, or the provider without OpenID Connect the entry point signed the person in at.
    /// An identity that names none is nobody: the same identifier could be someone else's.
    /// </summary>
    private static string? IssuerOf(ClaimsPrincipal user) => (user.FindFirst(ClaimsUserAuthorization.IssuerClaim) ?? user.FindFirst(UserAuthorizationModule.ProviderClaim))?.Value;

    private bool IsThePersonThemselves(ClaimsPrincipal user) =>
        PersonalTokenIdentity.LimitsOf(user) is null && user.FindFirst(ClaimsUserAuthorization.ConsentClaim) is null && IsInternal();

    private bool IsInternal()
    {
        try
        {
            authorization.RequireInternalUser();
            return true;
        }
        catch (NotAnInternalUserException)
        {
            return false;
        }
    }

    /// <summary>A clock ahead of this one does not make a reading more recent than the next ones.</summary>
    private DateTimeOffset NotLater(DateTimeOffset read)
    {
        var now = clock.GetUtcNow();
        return read > now ? now : read;
    }
}
