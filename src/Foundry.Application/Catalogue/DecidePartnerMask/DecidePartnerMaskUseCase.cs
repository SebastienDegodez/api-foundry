using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="DecidePartnerMaskCommand"/> (FR-602): the caller must manage the partners (« Partners: Manage », A2.2) for a team that owns the API in the catalogue
/// the last pass kept, as for an opening, else <see cref="PartnersManagementMissingException"/> for a member of that team and <see cref="PartnerOpeningReservedToOwnerTeamException"/> for anyone else (an identity of a
/// partner company belongs to no team). A mask is put on what the contract in force holds
/// (<see cref="MaskableContract.Admit"/>): refused for a part it does not hold, and for a field a request requires. It holds
/// for every partner company, whether the API is opened to it yet or not. A mask is lifted whatever the contract became.
/// Masking what is masked, or lifting what is not, traces nothing; otherwise one entry is appended, naming the caller, dated
/// by the clock. The views of the partners lose what is masked when they are next written: the entry point has them written
/// at once, and each pass writes them again.
/// </summary>
public sealed class DecidePartnerMaskUseCase(
    IKeptCatalogueGateway catalogue, IKeptApiOperationsGateway operations, IPartnerDecisionJournalGateway journal, TimeProvider clock, IUserAuthorization authorization)
{
    public async Task HandleAsync(DecidePartnerMaskCommand command, CancellationToken cancellationToken)
    {
        var (id, api, part, kind, by) = command;
        var kept = await SeenCatalogue.ReadAsync(catalogue, authorization.TeamSpaces(), cancellationToken);
        _ = OwnerTeamRight.ToManagePartners(api, kept, authorization).DecidingTeam() ?? throw new PartnerOpeningReservedToOwnerTeamException(api);
        var mask = kind == PartnerMaskKind.Masking
            ? await AdmittedAsync(kept!.Entries.Named(api)!, part, cancellationToken)
            : new PartnerMask(part, null);
        var traced = await journal.ReadMasksAsync(cancellationToken);
        if (traced.Decide(new PartnerMaskMove(new ApiMask(api, mask), kind), new PartnerDecisionTrace(by, clock.GetUtcNow())) is not { } decision)
        {
            return;
        }

        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await journal.RecordAsync(id, decision, budget.Token);
    }

    /// <summary>The mask of this part of the contract in force; an API whose operations no pass described holds nothing to mask.</summary>
    private async Task<PartnerMask> AdmittedAsync(CatalogueEntry entry, MaskedPart part, CancellationToken cancellationToken)
    {
        var described = await MaskedDescriptions.DescribedAsync(operations, entry.Api.Identity, cancellationToken) ?? new CatalogueOperationDescription([]);
        return MaskedDescription.Maskable(described, entry.Examples).Admit(part);
    }
}
