using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>The personal tokens of a person, and when their groups were last read; no date before the first token.</summary>
public sealed record PersonalTokensViewModel(IReadOnlyList<PersonalTokenViewModel> Tokens, DateTimeOffset? GroupsReadAt);

/// <summary>One personal token: its identifier, its name, its team space, its permission (<c>reading</c>, <c>generation</c>, <c>proposal</c>), the last day it serves and whether that day is over.</summary>
public sealed record PersonalTokenViewModel(string Id, string Name, string Space, string Permission, DateOnly ExpiresOn, bool Expired)
{
    internal static PersonalTokenViewModel Of(PersonalToken token, DateTimeOffset now)
    {
        var ((_, name), ((space, permission), validity)) = token.Grant;
        return new(token.Key.Id.Text, name.Value, space.Value, PersonalTokenPermissions.TextOf(permission), validity.LastDay, validity.IsOverAt(now));
    }
}
