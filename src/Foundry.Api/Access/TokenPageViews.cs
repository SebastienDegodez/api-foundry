using Foundry.Api.Shared;
using Foundry.Application.Access;

namespace Foundry.Api.Access;

/// <summary>A page of the personal tokens of the person signed in, as JSON (A6.1).</summary>
internal sealed record PersonalTokensPageView(IReadOnlyList<PersonalTokenViewModel> Tokens, DateTimeOffset? GroupsReadAt, TokenPolicyViewModel Policy, PageView Page)
{
    public static PersonalTokensPageView Of(PersonalTokensViewModel mine, Paging paging)
    {
        var (rows, page) = paging.Cut(mine.Tokens);
        return new(rows, mine.GroupsReadAt, mine.Policy, page);
    }
}

/// <summary>A page of the personal tokens an administrator looks after, as JSON (A6.4).</summary>
internal sealed record IssuedTokensPageView(IReadOnlyList<IssuedTokenViewModel> Tokens, PageView Page)
{
    public static IssuedTokensPageView Of(IssuedTokensViewModel issued, Paging paging)
    {
        var (rows, page) = paging.Cut(issued.Tokens);
        return new(rows, page);
    }
}
