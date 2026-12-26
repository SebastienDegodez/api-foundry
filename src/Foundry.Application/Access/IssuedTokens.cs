using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>
/// The personal tokens as their administrators read them, whichever part of them they look after: whose each is, when it last served and whether it sleeps.
/// Takes its port as an argument.
/// </summary>
internal static class IssuedTokens
{
    internal static async Task<IssuedTokensViewModel> ToldAsync(
        IEnumerable<PersonalToken> tokens, DateTimeOffset now, IIssuedTokenSources sources, CancellationToken cancellationToken)
    {
        var told = ToldTokens.At(now, tokens);
        var last = await sources.LastUsesOfAsync(told.Fingerprints, cancellationToken);
        var readings = new Dictionary<PersonId, PersonReading?>();
        foreach (var person in told.People)
        {
            readings[person] = await ReadingOfAsync(person, sources, cancellationToken);
        }

        return new IssuedTokensViewModel([.. told.Tokens.Select(token => Issued(token, readings[token.Grant.Label.Person], now, last))]);
    }

    private static IssuedTokenViewModel Issued(PersonalToken token, PersonReading? reading, DateTimeOffset now, IReadOnlyDictionary<TokenFingerprint, DateTimeOffset?> uses) =>
        new(reading?.Person.Standing.Login ?? token.Grant.Label.Person.Subject, PersonalTokenViewModel.Of(token, now, uses, reading));

    /// <summary>What was last read of one person may be damaged: the others are told all the same, and their token can still be revoked.</summary>
    private static async Task<PersonReading?> ReadingOfAsync(PersonId person, IIssuedTokenSources sources, CancellationToken cancellationToken)
    {
        try
        {
            return await sources.LastReadingOfAsync(person, cancellationToken);
        }
        catch (PersonalTokensUnreadableException)
        {
            return null;
        }
    }
}
