using Foundry.Application.Shared.Contract;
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
    private readonly CorrectContractUseCase correct;
    private readonly IContractCorrectionWording wording;
    private readonly ContractCorrections corrections;
    private readonly CorrectionPreviews previews;

    public PreviewContractCorrectionUseCase(
        CorrectContractUseCase correct,
        ClassifyCompatibilityUseCase classify,
        ITeamRepositoryReads reads,
        IPullRequestLanguagesGateway languages,
        IContractCorrectionWording wording,
        IDeliveryChecks checks)
    {
        this.correct = correct;
        this.wording = wording;
        corrections = new ContractCorrections(classify, languages);
        previews = new CorrectionPreviews(reads, checks);
    }

    public ContractCorrectionPreviewViewModel Preview(PreviewContractCorrectionQuery query) =>
        previews.Preview(
            query.TeamSpaceId,
            corrections.Prepared(
                query.TeamSpaceId,
                correct.Correct(new CorrectContractQuery(query.TeamSpaceId, query.Contract)),
                (language, correction, compatibility) => new PullRequestText(
                    wording.Title(language, correction.Path),
                    wording.Body(language, query.Author.Name, correction, compatibility))));
}
