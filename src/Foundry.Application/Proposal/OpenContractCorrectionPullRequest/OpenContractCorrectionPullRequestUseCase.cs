using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="OpenContractCorrectionPullRequestCommand"/> (E1.9, E1.15, principle 1). The contract is corrected
/// again; one read in Microcks is refused (<see cref="ContractNotInRepositoryException"/>, E2.4), one without corrected
/// finding too (<see cref="ContractCorrectionEmptyException"/>). The base is the repository and branch the contract was
/// read from, which an administrator bound to the team space; one its settings do not allow is refused as one the forge
/// does not reach (<see cref="ForgeRepositoryNotFoundException"/>, §11 Isolation). Then the forge opens the pull request
/// of the one corrected file, on a base that must still hold the contract as Foundry read it, and only once the checks of
/// E1.10 find no failure in the corrected contract and the pull request text (<c>DeliveryBlockedException</c>, P-I5), the
/// checks the preview showed. Once opened it is journaled in the name of its author, so that the overview lists it
/// (E1.13).
/// </summary>
public sealed class OpenContractCorrectionPullRequestUseCase
{
    private readonly IContractCorrections correct;
    private readonly IContractCompatibilities compatibility;
    private readonly ITeamRepositoryReads reads;
    private readonly IPullRequestLanguagesGateway languages;
    private readonly IContractCorrectionWording wording;
    private readonly IPullRequestForgeGateway forge;
    private readonly IDeliveryChecks checks;
    private readonly IContractChangeJournal journal;

    public OpenContractCorrectionPullRequestUseCase(
        IContractCorrections correct,
        IContractCompatibilities compatibility,
        ITeamRepositoryReads reads,
        IPullRequestLanguagesGateway languages,
        IContractCorrectionWording wording,
        IPullRequestForgeGateway forge,
        IDeliveryChecks checks,
        IContractChangeJournal journal)
    {
        this.correct = correct;
        this.compatibility = compatibility;
        this.reads = reads;
        this.languages = languages;
        this.wording = wording;
        this.forge = forge;
        this.checks = checks;
        this.journal = journal;
    }

    public OpenedPullRequest Handle(OpenContractCorrectionPullRequestCommand command) =>
        CorrectionPullRequests.Open(
            command.TeamSpaceId,
            ContractCorrections.Prepared(
                command.TeamSpaceId,
                correct.Correct(new CorrectContractQuery(command.TeamSpaceId, command.Contract)),
                compatibility.Classify,
                languages.Of,
                (language, correction, compatibility) => new PullRequestText(
                    wording.Title(language, correction.Path),
                    wording.Body(language, command.Author.Name, correction, compatibility))),
            command.Previewed,
            command.Author,
            ContractChange.Correction,
            repository => reads.SettingsOf(command.TeamSpaceId).Reaches(repository, () => reads.BoundTo(command.TeamSpaceId)),
            forge,
            checks,
            journal);
}
