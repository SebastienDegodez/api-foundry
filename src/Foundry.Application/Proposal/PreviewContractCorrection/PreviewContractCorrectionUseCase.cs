using Foundry.Application.Shared;
using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="PreviewContractCorrectionQuery"/> (E1.9, E1.15): the pull request the corrected contract would open,
/// its file, diff, why each change, title and body, and whether it can be delivered: only a contract of the team's
/// repository that the team space allows, with at least one finding corrected (E2.4, §11 Isolation); and its compatibility
/// with the current contract, by <c>diff.classifier v1</c> (E1.14); and the checks of E1.10 on what the pull request would
/// carry, the corrected contract and its title and body, as before any delivery (PRD §19, Prévisualisation avant PR, zone
/// 5). Nothing is written: any member of the
/// team space previews (<see cref="IUserAuthorization.RequireTeamMember"/>).
/// </summary>
public sealed class PreviewContractCorrectionUseCase
{
    private readonly IContractCorrectionAnswers correct;
    private readonly IContractChangeSources sources;
    private readonly IContractCorrectionWording wording;

    public PreviewContractCorrectionUseCase(
        IContractCorrectionAnswers correct,
        IContractChangeSources sources,
        IContractCorrectionWording wording)
    {
        this.correct = correct;
        this.sources = sources;
        this.wording = wording;
    }

    public async ValueTask<ContractCorrectionPreviewViewModel> PreviewAsync(PreviewContractCorrectionQuery query, CancellationToken cancellationToken)
    {
        sources.User().RequireTeamMember(query.TeamSpaceId);
        var correction = await correct.CorrectAsync(query.TeamSpaceId, query.Contract, cancellationToken);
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
