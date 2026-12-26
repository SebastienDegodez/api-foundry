using Foundry.Application.Shared;
using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>
/// Handles <see cref="DeclareForgeOrganisationCommand"/> (EP-007, principle 7): for an administrator of the instance signed in to the web
/// page, asked before what they typed is read. The organisation must be new (<see cref="TrustedForges.Declare"/>), then its issuer must
/// answer for it (<see cref="IForgeIssuersGateway.RequireAsync"/>); nothing is kept otherwise. The issuer is asked while the journal is free,
/// so the organisation is admitted again, and the decision dated, when it is kept.
/// </summary>
public sealed class DeclareForgeOrganisationUseCase(
    IForgeTrustJournalGateway journal, IForgeIssuersGateway issuers, IPersonSignedIn signedIn, TimeProvider clock, IUserAuthorization authorization)
{
    public async Task HandleAsync(DeclareForgeOrganisationCommand command, CancellationToken cancellationToken)
    {
        var person = ForgeAdministrator.Of(authorization, signedIn);
        var organisation = command.Organisation.Read();
        _ = Declaring(await journal.ReadAsync(cancellationToken));
        await issuers.RequireAsync(organisation.Id, cancellationToken);
        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await journal.RecordAsync(command.Id, Declaring, budget.Token);

        ForgeTrustDecision Declaring(TrustedForges held) => held.Declare(organisation, new RoleTrace(person, clock.GetUtcNow()));
    }
}
