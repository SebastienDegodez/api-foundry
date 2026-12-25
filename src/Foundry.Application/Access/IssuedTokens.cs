using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>
/// The personal tokens as their administrators read them, whichever part of them they look after: whose each is and when it last served.
/// Takes its ports as arguments.
/// </summary>
internal static class IssuedTokens
{
    internal static async Task<IssuedTokensViewModel> ToldAsync(
        IEnumerable<PersonalToken> tokens, DateTimeOffset now, ITokenUsesGateway uses, IPersonReadingsGateway readings, CancellationToken cancellationToken)
    {
        var told = ToldTokens.At(now, tokens);
        var last = await uses.LastOfAsync(told.Fingerprints, cancellationToken);
        var names = new Dictionary<PersonId, string>();
        foreach (var person in told.People)
        {
            names[person] = await NameOfAsync(person, readings, cancellationToken);
        }

        return new IssuedTokensViewModel([.. told.Tokens.Select(token => new IssuedTokenViewModel(names[token.Grant.Label.Person], PersonalTokenViewModel.Of(token, now, last)))]);
    }

    /// <summary>What was last read of one person may be damaged: the others are told all the same, and their token can still be revoked.</summary>
    private static async Task<string> NameOfAsync(PersonId person, IPersonReadingsGateway readings, CancellationToken cancellationToken)
    {
        try
        {
            return (await readings.FindAsync(person, cancellationToken))?.Person.Standing.Login ?? person.Subject;
        }
        catch (PersonalTokensUnreadableException)
        {
            return person.Subject;
        }
    }
}
