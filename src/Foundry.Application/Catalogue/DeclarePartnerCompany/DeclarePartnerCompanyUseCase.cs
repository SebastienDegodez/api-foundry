using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="DeclarePartnerCompanyCommand"/> (FR-603, Q1, Q2, Q4): for an administrator of the instance alone
/// (<see cref="IUserAuthorization.RequireAdministrator"/>). The issuer must be one that may federate a partner
/// (<see cref="PartnerIssuerRules.Admit"/>: never an internal issuer), then the company and its issuer must be new
/// (<see cref="PartnerCompanies.Admit"/>); nothing is kept on a refusal. The declaration is appended with the name of the
/// administrator, dated by the clock. It opens no API: a company sees nothing until an owner team opens one to it.
/// </summary>
public sealed class DeclarePartnerCompanyUseCase(
    IUserAuthorization authorization, IPartnerIssuerSettings issuers, IPartnerCompanyJournalGateway companies, TimeProvider clock)
{
    public async Task HandleAsync(DeclarePartnerCompanyCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        authorization.RequireAdministrator();
        var (id, company, by) = command;
        issuers.Rules().Admit(company.Issuer);
        (await companies.ReadAsync(cancellationToken)).Admit(company);
        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await companies.RecordAsync(id, new PartnerDeclaration(company, new PartnerDecisionTrace(by, clock.GetUtcNow())), budget.Token);
    }
}
