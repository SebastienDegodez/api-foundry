using Foundry.Application.Shared;

namespace Foundry.Application.Access;

/// <summary>
/// Lists every personal token of the instance and whose each is (A6.4), for its administrators alone, signed in to the web page: an agent
/// carries their groups and reads none.
/// </summary>
public sealed class ListInstanceTokensUseCase(IIssuedTokenSources sources, IPersonSignedIn signedIn, TimeProvider clock, IUserAuthorization authorization)
{
    public async Task<IssuedTokensViewModel> HandleAsync(CancellationToken cancellationToken)
    {
        authorization.RequireAdministrator();
        _ = signedIn.Read() ?? throw new WebSignInRequiredException();
        return await IssuedTokens.ToldAsync(await sources.TokensAsync(cancellationToken), clock.GetUtcNow(), sources, cancellationToken);
    }
}
