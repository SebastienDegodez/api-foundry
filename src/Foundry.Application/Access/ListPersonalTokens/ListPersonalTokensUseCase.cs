using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>
/// Lists the personal tokens of the person who signed in, theirs alone, whatever became of their roles (A6.4), the most recent first, those
/// that serve no more told apart, with their last use; and when their groups were last read, which their tokens rely on. Never a token
/// nor its fingerprint.
/// </summary>
public sealed class ListPersonalTokensUseCase(
    IPersonalTokenRepository tokens, ITokenUsesGateway uses, IPersonReadingsGateway readings, IPersonSignedIn signedIn, TimeProvider clock)
{
    public async Task<PersonalTokensViewModel> HandleAsync(CancellationToken cancellationToken)
    {
        var person = (signedIn.Read() ?? throw new WebSignInRequiredException()).Person.Id;
        var now = clock.GetUtcNow();
        var told = ToldTokens.At(now, await tokens.OfAsync(person, cancellationToken));
        var last = await uses.LastOfAsync(told.Fingerprints, cancellationToken);
        var read = await readings.FindAsync(person, cancellationToken);
        return new PersonalTokensViewModel([.. told.Tokens.Select(token => PersonalTokenViewModel.Of(token, now, last, read))], read?.ReadAt);
    }
}
