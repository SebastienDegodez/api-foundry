using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="DeclarePartnerCompanyCommand"/> (FR-603, Q1, Q2, Q4): for an administrator of the instance alone
/// (<see cref="IUserAuthorization.RequireAdministrator"/>). The issuer must be one that may federate a partner
/// (<see cref="PartnerIssuerRules.Admit"/>: never an internal issuer), then the company and its issuer must be new
/// (<see cref="PartnerCompanies.Admit"/>); nothing is kept on a refusal. The declaration is appended with the name of the
/// administrator, dated by the clock. It opens no API: a company sees nothing until an owner team opens one to it,
/// one declared again after its withdrawal like any other.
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
        var known = await companies.ReadAsync(cancellationToken);
        var declared = PartnerCompanyChange.Declaring(company.Beginning(known.Journal));
        known.Admit(declared);
        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await companies.RecordAsync(new PartnerCompanyDecision(declared, new PartnerSignature(id, new PartnerDecisionTrace(by, clock.GetUtcNow()))), budget.Token);
    }
}
