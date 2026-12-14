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
    private readonly IContractTrafficUpdates update;
    private readonly IProposedCompatibility compatibility;
    private readonly ITeamRepositoryReads reads;
    private readonly IPullRequestLanguagesGateway languages;
    private readonly IContractUpdateWording wording;
    private readonly IPullRequestForgeGateway forge;
    private readonly IAsyncDeliveryChecks checks;
    private readonly IContractChangeJournal journal;

    public OpenContractUpdatePullRequestUseCase(
        IContractTrafficUpdates update,
        IProposedCompatibility compatibility,
        ITeamRepositoryReads reads,
        IPullRequestLanguagesGateway languages,
        IContractUpdateWording wording,
        IPullRequestForgeGateway forge,
        IAsyncDeliveryChecks checks,
        IContractChangeJournal journal)
    {
        this.update = update;
        this.compatibility = compatibility;
        this.reads = reads;
        this.languages = languages;
        this.wording = wording;
        this.forge = forge;
        this.checks = checks;
        this.journal = journal;
    }

    public async ValueTask<OpenedPullRequest> HandleAsync(OpenContractUpdatePullRequestCommand command, CancellationToken cancellationToken)
    {
        var correction = await update.UpdateAsync(command.TeamSpaceId, command.Api, cancellationToken);
        var prepared = ContractCorrections.Prepared(
            correction,
            await compatibility.ClassifyAsync(correction.Current, correction.Revised, cancellationToken),
            await languages.OfAsync(command.TeamSpaceId, cancellationToken),
            (language, drafted, classified) => new PullRequestText(
                wording.Title(language, drafted.Path),
                wording.Body(language, command.Author.Name, drafted, classified)));
        var reaches = (await reads.SettingsOfAsync(command.TeamSpaceId, cancellationToken))
            .Reaches(CorrectionPullRequests.BaseOf(prepared).Repository, () => reads.BoundTo(command.TeamSpaceId));
        CorrectionPullRequests.Admitted(prepared, command.Previewed, reaches);
        var candidate = prepared.Candidate();
        var report = await checks.CheckAsync(candidate, cancellationToken);
        var opened = await forge.OpenAsync(CorrectionPullRequests.Delivery(prepared, candidate, report), cancellationToken);
        await ContractChangeTraces.TraceAsync(delivered => journal.RecordAsync(command.TeamSpaceId, delivered, cancellationToken), journal.NotKept,
            journal.Now(), command.Author, new ChangedContract(ContractChange.Update, prepared.Path), opened);
        return opened;
    }
}
