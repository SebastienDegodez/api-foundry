using Foundry.Application.Shared.Contract;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="PreviewContractUpdateQuery"/> (E2.10, E2.13): the contract correction flow with the update to the
/// traffic in place of the audit. Contract governance updates the contract (<see cref="UpdateContractToTrafficUseCase"/>);
/// its preview is that of any correction: file, diff, why each change, title and body in the team space's language,
/// compatibility (E1.14), checks of E1.10, and whether it can be delivered, only onto the repository it was read from
/// (E2.4). Nothing is written.
/// </summary>
public sealed class PreviewContractUpdateUseCase
{
    private readonly UpdateContractToTrafficUseCase update;
    private readonly ClassifyCompatibilityUseCase classify;
    private readonly IPullRequestLanguagesGateway languages;
    private readonly IContractUpdateWording wording;
    private readonly CorrectionPreviews previews;

    public PreviewContractUpdateUseCase(
        UpdateContractToTrafficUseCase update,
        ClassifyCompatibilityUseCase classify,
        ITeamRepositoryReads reads,
        IPullRequestLanguagesGateway languages,
        IContractUpdateWording wording,
        IDeliveryChecks checks)
    {
        this.update = update;
        this.classify = classify;
        this.languages = languages;
        this.wording = wording;
        previews = new CorrectionPreviews(reads, checks);
    }

    public ContractCorrectionPreviewViewModel Preview(PreviewContractUpdateQuery query) =>
        previews.Preview(
            query.TeamSpaceId,
            ContractCorrections.Prepared(
                query.TeamSpaceId,
                update.Update(new UpdateContractToTrafficQuery(query.TeamSpaceId, query.Api)),
                classify.Classify,
                languages.Of,
                (language, correction, compatibility) => new PullRequestText(
                    wording.Title(language, correction.Path),
                    wording.Body(language, query.Author.Name, correction, compatibility))));
}
