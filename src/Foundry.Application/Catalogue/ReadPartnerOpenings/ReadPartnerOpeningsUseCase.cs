using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadPartnerOpeningsQuery"/> (FR-601, FR-602, Q1): for an internal person alone
/// (<see cref="IUserAuthorization.RequireInternalUser"/>), each company the platform declares and whether the journal opens
/// the API to it, what is masked from every partner, the decisions about the API, the most recent first, and whether the
/// caller belongs to a team that owns it in the catalogue the last pass kept, the one condition to decide; for them alone,
/// what may still be masked in the contract in force. An API the caller does not see in that catalogue, private to another
/// team (A5.2) or absent from it, answers as one that does not exist: no opening, no mask, no decision.
/// </summary>
public sealed class ReadPartnerOpeningsUseCase(
    IKeptCatalogueGateway catalogue, IKeptApiOperationsGateway operations, IPartnerCompaniesGateway companies, IKeptPartnerDecisionsGateway journal, IUserAuthorization authorization)
{
    public async Task<PartnerOpeningsViewModel> HandleAsync(ReadPartnerOpeningsQuery query, CancellationToken cancellationToken)
    {
        authorization.RequireInternalUser();
        var api = query.Api;
        var teams = authorization.TeamSpaces();
        var seen = await SeenCatalogue.ReadAsync(catalogue, teams, cancellationToken);
        var declared = await companies.ReadAsync(cancellationToken);
        // An API the caller does not see, private to another team (A5.2) or absent, has neither opening, mask nor decision for them.
        if (seen?.Entries.Named(api) is not { } entry)
        {
            return new(api, false, Openings(declared, PartnerDecisions.None, api));
        }

        var decisions = await journal.ReadAsync(cancellationToken);
        var masks = await journal.ReadMasksAsync(cancellationToken);
        var described = await operations.ReadAsync(entry.Api.Identity, cancellationToken);
        var contract = MaskedDescription.Maskable(described ?? new CatalogueOperationDescription([]), entry.Examples);
        var changeable = seen.OwnerTeamOf(api, teams) is not null;
        var inForce = masks.InForce(api);
        return new(api, changeable, Openings(declared, decisions, api))
        {
            Decisions = [.. decisions.About(api).Select(decision => new PartnerDecisionViewModel(
                decision.Trace.By.Name, decision.Trace.At, decision.Company.Value,
                declared.NameOf(decision.Company), decision.Move.Kind))],
            Masks = [.. inForce.Select(mask => new PartnerMaskInForceViewModel(PartnerMaskViewModel.Of(mask), described is null ? PartnerMaskStanding.Hiding : contract.StandingOf(mask)))],
            MaskDecisions = [.. masks.About(api).Select(PartnerMaskDecisionViewModel.Of)],
            Maskable = changeable ? [.. contract.Where(operation => !inForce.Hide(operation.Named)).Select(operation => Maskable(operation, inForce))] : [],
        };
    }

    private static IReadOnlyList<PartnerCompanyOpeningViewModel> Openings(PartnerCompanies declared, PartnerDecisions decisions, ApiName api) =>
        [.. declared.Select(declaration => declaration.Declared.Company)
            .Select(company => new PartnerCompanyOpeningViewModel(company.Id.Value, company.Name, decisions.IsOpen(new PartnerOpening(api, company.Id))))];

    private static MaskableOperationViewModel Maskable(MaskableOperation operation, PartnerMasks masks) => new(
        operation.Named.Key.Value,
        operation.Named.Id?.Text ?? operation.Named.Key.Value,
        [.. operation.Parts.Fields.Where(field => !masks.Hide(operation.Named, field.Spot))
            .Select(field => new MaskableFieldViewModel(PartnerMaskedFieldViewModel.Of(field.Spot), field.RequiredInRequest()))],
        [.. operation.Parts.Examples.Where(example => !masks.Hide(operation.Named, example))]);
}
