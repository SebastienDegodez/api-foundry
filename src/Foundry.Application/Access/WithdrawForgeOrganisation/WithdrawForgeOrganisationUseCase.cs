using Foundry.Application.Shared;
using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>
/// Handles <see cref="WithdrawForgeOrganisationCommand"/> (EP-007, principle 7): for an administrator of the instance signed in to the web
/// page. The issuer is not asked: an organisation that no longer exists is withdrawn as any other.
/// </summary>
public sealed class WithdrawForgeOrganisationUseCase(IForgeTrustJournalGateway journal, IPersonSignedIn signedIn, TimeProvider clock, IUserAuthorization authorization)
{
    public async Task HandleAsync(WithdrawForgeOrganisationCommand command, CancellationToken cancellationToken)
    {
        var trace = new RoleTrace(ForgeAdministrator.Of(authorization, signedIn), clock.GetUtcNow());
        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await journal.RecordAsync(command.Id, held => held.Withdraw(command.Organisation, trace), budget.Token);
    }
}
