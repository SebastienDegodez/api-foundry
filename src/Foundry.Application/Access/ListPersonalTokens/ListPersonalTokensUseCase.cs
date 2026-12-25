using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>
/// Lists the personal tokens of the person who signed in, theirs alone (A6.4), the most recent first, the expired ones told apart; and
/// when their groups were last read, which their tokens rely on. Never a token nor its fingerprint.
/// </summary>
public sealed class ListPersonalTokensUseCase(IPersonalTokenRepository tokens, IPersonReadingsGateway readings, IPersonSignedIn signedIn, TimeProvider clock)
{
    public async Task<PersonalTokensViewModel> HandleAsync(CancellationToken cancellationToken)
    {
        var person = (signedIn.Read() ?? throw new WebSignInRequiredException()).Person.Id;
        var now = clock.GetUtcNow();
        var created = await tokens.OfAsync(person, cancellationToken);
        var read = await readings.FindAsync(person, cancellationToken);
        return new PersonalTokensViewModel([.. created.Reverse().Select(token => PersonalTokenViewModel.Of(token, now))], read?.ReadAt);
    }
}
