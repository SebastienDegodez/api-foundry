using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>
/// Lists the personal tokens of the person who signed in, theirs alone, whatever became of their roles (A6.4), the most recent first, those
/// that serve no more told apart, with their last use; when their groups were last read, which their tokens rely on; and what the instance allows
/// (A6.2). Never a token nor its fingerprint.
/// </summary>
public sealed class ListPersonalTokensUseCase(
    IIssuedTokenSources sources, IKeptTokenPolicyGateway policies, IPersonSignedIn signedIn, TimeProvider clock)
{
    public async Task<PersonalTokensViewModel> HandleAsync(CancellationToken cancellationToken)
    {
        var person = (signedIn.Read() ?? throw new WebSignInRequiredException()).Person.Id;
        var now = clock.GetUtcNow();
        var told = ToldTokens.At(now, await sources.TokensOfAsync(person, cancellationToken));
        var last = await sources.LastUsesOfAsync(told.Fingerprints, cancellationToken);
        var read = await sources.LastReadingOfAsync(person, cancellationToken);
        var policy = (await policies.ReadAsync(cancellationToken)).InForce();
        return new PersonalTokensViewModel([.. told.Tokens.Select(token => PersonalTokenViewModel.Of(token, now, last, read))], read?.ReadAt, TokenPolicyViewModel.Of(policy));
    }
}
