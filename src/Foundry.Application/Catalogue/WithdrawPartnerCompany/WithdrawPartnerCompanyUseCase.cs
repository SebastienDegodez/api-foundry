using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="WithdrawPartnerCompanyCommand"/> (FR-603, NFR-07): for an administrator of the instance alone
/// (<see cref="IUserAuthorization.RequireAdministrator"/>). The company is one an administrator declared, not decided on since it
/// was read (<see cref="DecidedPartnerCompany"/>). The withdrawal is appended to the journal, which erases nothing: the past
/// decisions still name the company. It is no partner any more, its sessions, its tokens and its addresses are no one's; declared
/// again, it is another company, which starts from nothing (<see cref="PartnerCompanyDecisions.Beginning"/>).
/// </summary>
public sealed class WithdrawPartnerCompanyUseCase(IUserAuthorization authorization, IPartnerCompanyJournalGateway companies, TimeProvider clock)
{
    public async Task HandleAsync(WithdrawPartnerCompanyCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        authorization.RequireAdministrator();
        var (id, read, by) = command;
        var company = DecidedPartnerCompany.In(await companies.ReadAsync(cancellationToken), read);
        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await companies.RecordAsync(
            new PartnerCompanyDecision(PartnerCompanyChange.Withdrawing(company), new PartnerSignature(id, new PartnerDecisionTrace(by, clock.GetUtcNow()))), budget.Token);
    }
}
