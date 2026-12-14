using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="PreviewContractCorrectionQuery"/> (E1.9, E1.15): the pull request the corrected contract would open,
/// its file, diff, why each change, title and body, and whether it can be delivered: only a contract of the team's
/// repository that the team space allows, with at least one finding corrected (E2.4, §11 Isolation); and its compatibility
/// with the current contract, by <c>diff.classifier v1</c> (E1.14); and the checks of E1.10 on what the pull request would
/// carry, the corrected contract and its title and body, as before any delivery (PRD §19, Prévisualisation avant PR, zone
/// 5). Nothing is written.
/// </summary>
public sealed class PreviewContractCorrectionUseCase
{
    private readonly IContractCorrectionAnswers correct;
    private readonly IProposedCompatibility compatibility;
    private readonly IPullRequestLanguagesGateway languages;
    private readonly IContractCorrectionWording wording;
    private readonly CorrectionPreviews previews;

    public PreviewContractCorrectionUseCase(
        IContractCorrectionAnswers correct,
        IProposedCompatibility compatibility,
        ITeamRepositoryReads reads,
        IPullRequestLanguagesGateway languages,
        IContractCorrectionWording wording,
        IAsyncDeliveryChecks checks)
    {
        this.correct = correct;
        this.compatibility = compatibility;
        this.languages = languages;
        this.wording = wording;
        previews = new CorrectionPreviews(reads, checks);
    }

    public async ValueTask<ContractCorrectionPreviewViewModel> PreviewAsync(PreviewContractCorrectionQuery query, CancellationToken cancellationToken)
    {
        var correction = await correct.CorrectAsync(query.TeamSpaceId, query.Contract, cancellationToken);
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
