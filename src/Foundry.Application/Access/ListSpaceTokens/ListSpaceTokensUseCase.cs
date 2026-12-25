using Foundry.Application.Shared;

namespace Foundry.Application.Access;

/// <summary>
/// Handles <see cref="ListSpaceTokensQuery"/> (A6.4): the tokens of one team space and whose each is, for those who manage its members
/// (<see cref="SpaceMembers.RequireManagement"/>), signed in to the web page: an agent carries their groups and reads none. The tokens the
/// same people have in other spaces are not told.
/// </summary>
public sealed class ListSpaceTokensUseCase(IIssuedTokenSources sources, IPersonSignedIn signedIn, TimeProvider clock, IUserAuthorization authorization)
{
    public async Task<IssuedTokensViewModel> HandleAsync(ListSpaceTokensQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        SpaceMembers.RequireManagement(authorization, query.Space);
        _ = signedIn.Read() ?? throw new WebSignInRequiredException();
        var ofTheSpace = (await sources.TokensAsync(cancellationToken)).Where(token => token.Grant.Terms.Scope.Space == query.Space);
        return await IssuedTokens.ToldAsync(ofTheSpace, clock.GetUtcNow(), sources, cancellationToken);
    }
}
