using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>The personal tokens of a person, when their groups were last read, no date before the first token, and what the instance allows its tokens (A6.2).</summary>
public sealed record PersonalTokensViewModel(IReadOnlyList<PersonalTokenViewModel> Tokens, DateTimeOffset? GroupsReadAt, TokenPolicyViewModel Policy);

/// <summary>
/// One personal token: its identifier, its name, its team space, its permission (<c>reading</c>, <c>generation</c>, <c>proposal</c>, <c>administration</c>), the last day it serves and whether that day is over, whether it sleeps until its person signs in again (A6.2), not told when what was last read of them is missing or damaged,
/// its last use, at most <see cref="TokenUse.Precision"/> late, none when none was kept or when it is unknown, as what was kept cannot be read, and who revoked it, none while nobody did.
/// </summary>
public sealed record PersonalTokenViewModel(
    string Id, string Name, string Space, string Permission, DateOnly ExpiresOn, bool Expired, bool Asleep, DateTimeOffset? LastUsedAt, bool LastUseUnknown, TokenRevocationViewModel? Revoked)
{
    internal static PersonalTokenViewModel Of(PersonalToken token, DateTimeOffset now, IReadOnlyDictionary<TokenFingerprint, DateTimeOffset?> uses, PersonReading? reading)
    {
        var ((_, name), ((space, permission), validity)) = token.Grant;
        var kept = uses.TryGetValue(token.Key.Fingerprint, out var used);
        return new(token.Key.Id.Text, name.Value, space.Value, PersonalTokenPermissions.TextOf(permission), validity.LastDay, validity.IsOverAt(now), reading is not null && token.SleepsAt(now, reading),
            used, kept && used is null, token.Revocation is { } by ? new TokenRevocationViewModel(by.Person, by.At) : null);
    }
}

/// <summary>Who revoked a personal token, and when.</summary>
public sealed record TokenRevocationViewModel(string Person, DateTimeOffset At);
