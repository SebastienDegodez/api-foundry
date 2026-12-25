using Foundry.Application.Shared;
using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>Lists every personal token of the instance and whose each is (A6.4), for its administrators alone.</summary>
public sealed class ListInstanceTokensUseCase(
    IPersonalTokenRepository tokens, ITokenUsesGateway uses, IPersonReadingsGateway readings, TimeProvider clock, IUserAuthorization authorization)
{
    public async Task<IssuedTokensViewModel> HandleAsync(CancellationToken cancellationToken)
    {
        authorization.RequireAdministrator();
        return await IssuedTokens.ToldAsync(await tokens.AllAsync(cancellationToken), clock.GetUtcNow(), uses, readings, cancellationToken);
    }
}
