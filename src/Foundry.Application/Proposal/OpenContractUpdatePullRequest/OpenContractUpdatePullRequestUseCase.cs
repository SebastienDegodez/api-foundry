using Foundry.Application.Shared.Contract;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="OpenContractUpdatePullRequestCommand"/> (E2.10, E2.13, principle 1): the contract is updated to its
/// traffic again and opened as any contract correction is: only onto the repository and branch it was read from, which the
/// team space allows (E2.4, §11 Isolation), only with the digest previewed (<see cref="ContractCorrectionOutdatedException"/>),
/// only when something changes (<see cref="ContractCorrectionEmptyException"/>), only once the checks of E1.10 find no
/// failure (<c>DeliveryBlockedException</c>). A person opens it; Foundry never does by itself.
/// </summary>
public sealed class OpenContractUpdatePullRequestUseCase
{
    private readonly UpdateContractToTrafficUseCase update;
    private readonly IContractUpdateWording wording;
    private readonly ContractCorrections corrections;
    private readonly CorrectionPullRequests pullRequests;

    public OpenContractUpdatePullRequestUseCase(
        UpdateContractToTrafficUseCase update,
        ClassifyCompatibilityUseCase classify,
        ITeamRepositoryReads reads,
        IPullRequestLanguagesGateway languages,
        IContractUpdateWording wording,
        IPullRequestForgeGateway forge,
        IDeliveryChecks checks,
        ContractChangeTrace trace)
    {
        this.update = update;
        this.wording = wording;
        corrections = new ContractCorrections(classify, languages);
        pullRequests = new CorrectionPullRequests(reads, forge, checks, trace);
    }

    public OpenedPullRequest Handle(OpenContractUpdatePullRequestCommand command) =>
        pullRequests.Open(
            command.TeamSpaceId,
            corrections.Prepared(
                command.TeamSpaceId,
                update.Update(new UpdateContractToTrafficQuery(command.TeamSpaceId, command.Api)),
                (language, correction, compatibility) => new PullRequestText(
                    wording.Title(language, correction.Path),
                    wording.Body(language, command.Author.Name, correction, compatibility))),
            command.Previewed,
            command.Author,
            ContractChange.Update);
}
