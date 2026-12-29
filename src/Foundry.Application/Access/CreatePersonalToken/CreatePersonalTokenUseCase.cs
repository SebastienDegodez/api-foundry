using Foundry.Application.Shared;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>
/// Handles <see cref="CreatePersonalTokenCommand"/> (A6.1, A6.3): for a person signed in to the web page, in a team space where they have a
/// role, within what the instance allows its tokens (A6.2). The permission may be stronger than their role, as it only bounds what the role gives, at each call; the administration alone is given by
/// who administers the space (<see cref="SpaceAdministrationMissingException"/>). Their identity as it was
/// just read is kept with its date, since the calls of the token rely on it. Tokens of theirs that cannot be read take no other one: nothing
/// is written, as they would never see it in their list.
/// </summary>
public sealed class CreatePersonalTokenUseCase(
    ICreatedTokens tokens, IKeptTokenPolicyGateway policies, IPersonSignedIn signedIn, TimeProvider clock, IUserAuthorization authorization)
{
    public async Task HandleAsync(CreatePersonalTokenCommand command, CancellationToken cancellationToken)
    {
        var reading = signedIn.Read() ?? throw new WebSignInRequiredException();
        var (id, fingerprint, typed) = command;
        var space = SpaceOf(typed.Space);
        authorization.RequireTeamMember(space);
        var name = TokenName.Named(typed.Name) ?? throw new TokenNameUnreadableException();
        var scope = new TokenScope(space, PersonalTokenPermissions.Read(typed.Permission) ?? throw new TokenPermissionUnreadableException());
        var terms = (await policies.ReadAsync(cancellationToken)).InForce().Grant(scope, typed.Days, clock.GetUtcNow());
        if (scope.Holds(TokenAbility.Administration) && !authorization.AdministeredTeamSpaces().Contains(space))
        {
            throw new SpaceAdministrationMissingException(space.Value);
        }

        var created = new PersonalToken(new TokenKey(id, fingerprint), new TokenGrant(new TokenLabel(reading.Person.Id, name), terms));
        _ = await tokens.OfAsync(reading.Person.Id, cancellationToken);
        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await tokens.KeepAsync(reading, budget.Token);
        await tokens.AddAsync(created, budget.Token);
    }

    private static TeamSpaceId SpaceOf(string? space) =>
        TeamSpaceId.IsTeamSpace(space) ? new TeamSpaceId(space!) : throw new NotATeamSpaceMemberException(space ?? string.Empty);
}
