using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadMaskablePartsQuery"/> (FR-602): for who manages the partners for the team that owns the API in the
/// catalogue the last pass kept, else <see cref="PartnersManagementMissingException"/> for a member of that team and
/// <see cref="PartnerOpeningReservedToOwnerTeamException"/> for anyone else, the fields and the examples of one operation of
/// the contract in force that no mask hides yet. An operation the contract does not hold, or masked whole, is refused with
/// <see cref="PartnerMaskTargetUnknownException"/>. One operation at a time: a large contract has thousands of fields.
/// </summary>
public sealed class ReadMaskablePartsUseCase(
    IKeptCatalogueGateway catalogue, IKeptApiOperationsGateway operations, IKeptPartnerDecisionsGateway journal, IUserAuthorization authorization)
{
    public async Task<MaskablePartsViewModel> HandleAsync(ReadMaskablePartsQuery query, CancellationToken cancellationToken)
    {
        var (api, key) = query;
        var kept = await SeenCatalogue.ReadAsync(catalogue, authorization.TeamSpaces(), cancellationToken);
        _ = OwnerTeamRight.ToManagePartners(api, kept, authorization).DecidingTeam() ?? throw new PartnerOpeningReservedToOwnerTeamException(api);
        var entry = kept!.Entries.Named(api)!;
        var described = await MaskedDescriptions.DescribedAsync(operations, entry.Api.Identity, cancellationToken) ?? new CatalogueOperationDescription([]);
        var contract = MaskedDescription.Maskable(described, entry.Examples);
        var masks = contract.Followed((await journal.ReadMasksAsync(cancellationToken)).InForce(api));
        var operation = contract.FirstOrDefault(held => held.Named.Key == key && !masks.Hide(held.Named)) ?? throw new PartnerMaskTargetUnknownException(new MaskedOperation(key));
        var about = masks.About(operation.Named);
        return new(
            key.Value,
            [.. operation.Parts.Fields.Where(field => !about.Cover(field.Spot))
                .Select(field => new MaskableFieldViewModel(PartnerMaskedFieldViewModel.Of(field.Spot), field.RequiredInRequest()))],
            [.. operation.Parts.Examples.Where(example => !masks.Hide(operation.Named, example))]);
    }
}
