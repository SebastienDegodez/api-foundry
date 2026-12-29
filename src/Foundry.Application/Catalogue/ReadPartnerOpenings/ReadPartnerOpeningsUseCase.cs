using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadPartnerOpeningsQuery"/> (FR-601, FR-602, Q1): for an internal person alone
/// (<see cref="IUserAuthorization.RequireInternalUser"/>), each company the platform declares and whether the journal opens
/// the API to it or its owner team has yet to confirm it, imported with the company, what is masked from every partner, the decisions about the API, the most recent first, and whether the
/// caller manages the partners for a team that owns it in the catalogue the last pass kept, the one condition to decide, or which of these teams they belong to without that right; for who decides alone,
/// the operations that may still be masked in the contract in force, how many texts name what is masked or what a company may not read (FR-607), and how many published breaking changes a company does not read whole (FR-609). An API the caller does not see in that catalogue, private to another
/// team (A5.2) or absent from it, answers as one that does not exist: no opening, no mask, no decision. One no team owns is refused with
/// <see cref="ApiWithoutOwnerException"/>: its masks name what its contract holds (A4.2).
/// </summary>
public sealed class ReadPartnerOpeningsUseCase(
    IKeptCatalogueGateway catalogue, IPartnerContentSources sources, IPartnerCompaniesGateway companies, IKeptPartnerDecisionsGateway journal, IUserAuthorization authorization)
{
    public async Task<PartnerOpeningsViewModel> HandleAsync(ReadPartnerOpeningsQuery query, CancellationToken cancellationToken)
    {
        authorization.RequireInternalUser();
        var api = query.Api;
        var teams = authorization.TeamSpaces();
        var seen = await SeenCatalogue.ReadAsync(catalogue, teams, cancellationToken);
        var right = OwnerTeamRight.ToManagePartners(api, seen, authorization);
        var declared = await companies.ReadAsync(cancellationToken);
        // An API the caller does not see, private to another team (A5.2) or absent, has neither opening, mask nor decision for them.
        if (seen?.Entries.Named(api) is not { } entry)
        {
            return new(api, false, Openings(declared, PartnerDecisions.None, api, _ => false));
        }

        var decisions = await journal.ReadAsync(cancellationToken);
        var masks = await journal.ReadMasksAsync(cancellationToken);
        var described = await MaskedDescriptions.DescribedAsync(sources, entry.Api.Identity, cancellationToken);
        var contract = MaskedDescription.Maskable(described ?? new CatalogueOperationDescription([]), entry.Examples);
        var changeable = right.Team is not null;
        var inForce = masks.InForce(api);
        var (texts, changes) = changeable ? await WithheldAsync(api, declared, decisions, inForce, cancellationToken) : (0, 0);
        return new(api, changeable, Openings(declared, decisions, api, company => declared.Awaits(company, entry, decisions)))
        {
            MissingRightIn = right.MissingIn,
            Decisions = [.. decisions.About(api).Select(decision => new PartnerDecisionViewModel(
                decision.Trace.By.Name, decision.Trace.At, decision.Company.Value,
                declared.NameOf(decision.Company), decision.Move.Kind))],
            Masks = [.. inForce.Select(mask => new PartnerMaskInForceViewModel(PartnerMaskViewModel.Of(mask), described is null ? PartnerMaskStanding.Hiding : contract.StandingOf(mask)))],
            MaskDecisions = [.. masks.About(api).Select(PartnerMaskDecisionViewModel.Of)],
            Maskable = changeable ? [.. contract.Where(operation => !inForce.Hide(operation.Named)).Select(operation => new MaskableOperationViewModel(operation.Named.Key.Value, operation.Named.Name()))] : [],
            Withheld = changeable && described is not null ? new MaskedDescription(described, entry.Examples, inForce).Withheld(PartnerExamples.VerifiedIn(entry.Examples)) + texts : 0,
            GuidesWithheld = changes,
        };
    }

    /// <summary>What the pass of the views withholds from the companies the API is open to, as it would write them now.</summary>
    private async Task<(int Texts, int Changes)> WithheldAsync(ApiName api, PartnerCompanies declared, PartnerDecisions decisions, PartnerMasks masks, CancellationToken cancellationToken)
    {
        var whole = await catalogue.ReadAsync(cancellationToken);
        var kept = whole!.SeenBy([], await catalogue.PrivateApisAsync(cancellationToken));
        var views = declared.Select(company => PartnerCatalogue.Project(company.Declared.Id, kept, decisions)).Where(view => view.Find(api) is not null).ToList();
        if (views.Count == 0)
        {
            // Nothing is read for no one; an API private to its team is not even in what the partners may be told of.
            return (0, 0);
        }

        var open = await OpenApis.ReadAsync(sources, kept, api, masks, cancellationToken);
        var names = await OpenApis.NamesAsync(sources, whole, declared, [open], cancellationToken);
        return open.WithheldFrom(views.Select(view => view.Showing(ApisShownOutside.Of(whole))), names);
    }

    private static IReadOnlyList<PartnerCompanyOpeningViewModel> Openings(PartnerCompanies declared, PartnerDecisions decisions, ApiName api, Func<PartnerCompanyId, bool> awaits) =>
        [.. declared.Select(declaration => declaration.Declared.Company)
            .Select(company => new PartnerCompanyOpeningViewModel(company.Id.Value, company.Name, decisions.IsOpen(new PartnerOpening(api, company.Id)), awaits(company.Id)))];
}
