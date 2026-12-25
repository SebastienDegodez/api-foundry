using Foundry.Application.Shared;
using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>
/// Handles <see cref="RevokePersonalTokenCommand"/> (A6.4): for the person of the token, whatever became of their roles, an administrator of its
/// team space, or one of the instance; anyone else reads <see cref="PersonalTokenNotFoundException"/>, as for a token nobody created. Only a
/// person signed in to the web page revokes, never a token nor an agent. A token that serves no more is left as it is: what
/// stopped it first is what the lists tell.
/// </summary>
public sealed class RevokePersonalTokenUseCase(IPersonalTokenRepository tokens, IPersonSignedIn signedIn, TimeProvider clock, IUserAuthorization authorization)
{
    public async Task HandleAsync(RevokePersonalTokenCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var revoker = (signedIn.Read() ?? throw new WebSignInRequiredException()).Person;
        var token = await tokens.FindAsync(command.Token, cancellationToken);
        if (token is null || !MayRevoke(revoker.Id, token.Grant))
        {
            throw new PersonalTokenNotFoundException();
        }

        var now = clock.GetUtcNow();
        if (!token.ServesAt(now))
        {
            return;
        }

        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await tokens.SaveAsync(token.Revoked(new TokenRevocation(revoker.Standing.Login, now)), budget.Token);
    }

    private bool MayRevoke(PersonId revoker, TokenGrant grant) =>
        grant.Label.Person == revoker || SpaceMembers.AreManagedBy(authorization, grant.Terms.Scope.Space);
}
