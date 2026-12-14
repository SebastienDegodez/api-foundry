using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="PreviewContractUpdateQuery"/> (E2.10, E2.13): the contract correction flow with the update to the
/// traffic in place of the audit. Contract governance updates the contract (<see cref="IContractTrafficUpdates"/>);
/// its preview is that of any correction: file, diff, why each change, title and body in the team space's language,
/// compatibility (E1.14), checks of E1.10, and whether it can be delivered, only onto the repository it was read from
/// (E2.4). Nothing is written.
/// </summary>
public sealed class PreviewContractUpdateUseCase
{
    private readonly IContractTrafficUpdates update;
    private readonly IProposedCompatibility compatibility;
    private readonly IPullRequestLanguagesGateway languages;
    private readonly IContractUpdateWording wording;
    private readonly CorrectionPreviews previews;

    public PreviewContractUpdateUseCase(
        IContractTrafficUpdates update,
        IProposedCompatibility compatibility,
        ITeamRepositoryReads reads,
        IPullRequestLanguagesGateway languages,
        IContractUpdateWording wording,
        IAsyncDeliveryChecks checks)
    {
        this.update = update;
        this.compatibility = compatibility;
        this.languages = languages;
        this.wording = wording;
        previews = new CorrectionPreviews(reads, checks);
    }

    public async ValueTask<ContractCorrectionPreviewViewModel> PreviewAsync(PreviewContractUpdateQuery query, CancellationToken cancellationToken)
    {
        var correction = await update.UpdateAsync(query.TeamSpaceId, query.Api, cancellationToken);
        return await previews.PreviewAsync(
            query.TeamSpaceId,
            ContractCorrections.Prepared(
                correction,
                await compatibility.ClassifyAsync(correction.Current, correction.Revised, cancellationToken),
                await languages.OfAsync(query.TeamSpaceId, cancellationToken),
                (language, drafted, classified) => new PullRequestText(
                    wording.Title(language, drafted.Path),
                    wording.Body(language, query.Author.Name, drafted, classified))),
            cancellationToken);
    }
}
