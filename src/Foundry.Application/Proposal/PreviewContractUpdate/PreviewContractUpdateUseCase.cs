using Foundry.Application.Shared;
using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="PreviewContractUpdateQuery"/> (E2.10, E2.13): the contract correction flow with the update to the
/// traffic in place of the audit. Contract governance updates the contract (<see cref="IContractTrafficUpdates"/>);
/// its preview is that of any correction: file, diff, why each change, title and body in the team space's language,
/// compatibility (E1.14), checks of E1.10, and whether it can be delivered, only onto the repository it was read from
/// (E2.4). Nothing is written: any member of the
/// team space previews (<see cref="IUserAuthorization.RequireTeamMember"/>).
/// </summary>
public sealed class PreviewContractUpdateUseCase
{
    private readonly IContractTrafficUpdates update;
    private readonly IContractChangeSources sources;
    private readonly IContractUpdateWording wording;

    public PreviewContractUpdateUseCase(
        IContractTrafficUpdates update,
        IContractChangeSources sources,
        IContractUpdateWording wording)
    {
        this.update = update;
        this.sources = sources;
        this.wording = wording;
    }

    public async ValueTask<ContractCorrectionPreviewViewModel> PreviewAsync(PreviewContractUpdateQuery query, CancellationToken cancellationToken)
    {
        sources.User().RequireTeamMember(query.TeamSpaceId);
        var correction = await update.UpdateAsync(query.TeamSpaceId, query.Api, cancellationToken);
        return await CorrectionPreviews.PreviewAsync(
            query.TeamSpaceId,
            ContractCorrections.Prepared(
                correction,
                await sources.ClassifyAsync(correction.Current, correction.Revised, cancellationToken),
                await sources.LanguageOfAsync(query.TeamSpaceId, cancellationToken),
                (language, drafted, classified) => new PullRequestText(
                    wording.Title(language, drafted.Path),
                    wording.Body(language, query.Author.Name, drafted, classified))),
            sources,
            cancellationToken);
    }
}
