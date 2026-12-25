using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>The personal tokens a list still tells at an instant (<see cref="PersonalToken.IsToldAt"/>), the most recent first.</summary>
internal sealed record ToldTokens(IReadOnlyList<PersonalToken> Tokens)
{
    internal IReadOnlyCollection<TokenFingerprint> Fingerprints => [.. Tokens.Select(token => token.Key.Fingerprint)];

    internal IEnumerable<PersonId> People => Tokens.Select(token => token.Grant.Label.Person).Distinct();

    internal static ToldTokens At(DateTimeOffset now, IEnumerable<PersonalToken> created) => new([.. created.Where(token => token.IsToldAt(now)).Reverse()]);
}
