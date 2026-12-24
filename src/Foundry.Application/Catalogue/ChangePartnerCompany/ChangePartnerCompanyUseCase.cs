using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ChangePartnerCompanyCommand"/> (FR-603): for an administrator of the instance alone
/// (<see cref="IUserAuthorization.RequireAdministrator"/>). The company is one an administrator declared, not decided on since it
/// was read (<see cref="DecidedPartnerCompany"/>); what changes follows the rules of the declaration: another issuer must be
/// one that may federate a partner (<see cref="PartnerIssuerRules.Admit"/>), and the name, the address and the issuer be no other
/// company's (<see cref="PartnerCompanies.Admit"/>). The change is appended to the journal; a form that changes nothing traces
/// nothing. Its identifier stays, so do the APIs open to it; its people stay signed in, unless their issuer is another one.
/// </summary>
public sealed class ChangePartnerCompanyUseCase(
    IUserAuthorization authorization, IPartnerIssuerSettings issuers, IPartnerCompanyJournalGateway companies, TimeProvider clock)
{
    public async Task HandleAsync(ChangePartnerCompanyCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        authorization.RequireAdministrator();
        var (id, read, form, by) = command;
        var known = await companies.ReadAsync(cancellationToken);
        var company = DecidedPartnerCompany.In(known, read);
        var change = PartnerCompanyChange.Changing(company, company.Become(company.Portal.Renamed(form.Name).MovedTo(form.Address), form.Federation));
        if (change.ChangesNothing)
        {
            return;
        }

        if (change.Federates)
        {
            issuers.Rules().Admit(form.Federation.Issuer);
        }

        known.Admit(change);
        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await companies.RecordAsync(new PartnerCompanyDecision(change, new PartnerSignature(id, new PartnerDecisionTrace(by, clock.GetUtcNow()))), budget.Token);
    }
}
