using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>The personal tokens of a person, and when their groups were last read; no date before the first token.</summary>
public sealed record PersonalTokensViewModel(IReadOnlyList<PersonalTokenViewModel> Tokens, DateTimeOffset? GroupsReadAt);

/// <summary>
/// One personal token: its identifier, its name, its team space, its permission (<c>reading</c>, <c>generation</c>, <c>proposal</c>), the last day it serves and whether that day is over,
/// its last use, at most <see cref="TokenUse.Precision"/> late, none when none was kept, and who revoked it, none while nobody did.
/// </summary>
public sealed record PersonalTokenViewModel(
    string Id, string Name, string Space, string Permission, DateOnly ExpiresOn, bool Expired, DateTimeOffset? LastUsedAt, TokenRevocationViewModel? Revoked)
{
    internal static PersonalTokenViewModel Of(PersonalToken token, DateTimeOffset now, IReadOnlyDictionary<TokenFingerprint, DateTimeOffset> uses)
    {
        var ((_, name), ((space, permission), validity)) = token.Grant;
        return new(token.Key.Id.Text, name.Value, space.Value, PersonalTokenPermissions.TextOf(permission), validity.LastDay, validity.IsOverAt(now),
            uses.TryGetValue(token.Key.Fingerprint, out var used) ? used : null, token.Revocation is { } by ? new TokenRevocationViewModel(by.Person, by.At) : null);
    }
}

/// <summary>Who revoked a personal token, and when.</summary>
public sealed record TokenRevocationViewModel(string Person, DateTimeOffset At);
