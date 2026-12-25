using Foundry.Application.Shared;
using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>
/// Handles <see cref="ListSpaceTokensQuery"/> (A6.4): the tokens of one team space and whose each is, for those who manage its members
/// (<see cref="SpaceMembers.RequireManagement"/>). The tokens the same people have in other spaces are not told.
/// </summary>
public sealed class ListSpaceTokensUseCase(
    IPersonalTokenRepository tokens, ITokenUsesGateway uses, IPersonReadingsGateway readings, TimeProvider clock, IUserAuthorization authorization)
{
    public async Task<IssuedTokensViewModel> HandleAsync(ListSpaceTokensQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        SpaceMembers.RequireManagement(authorization, query.Space);
        var ofTheSpace = (await tokens.AllAsync(cancellationToken)).Where(token => token.Grant.Terms.Scope.Space == query.Space);
        return await IssuedTokens.ToldAsync(ofTheSpace, clock.GetUtcNow(), uses, readings, cancellationToken);
    }
}
