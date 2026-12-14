using Foundry.Application.Shared;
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
    private readonly IContractCorrectionAnswers correct;
    private readonly IProposedCompatibility compatibility;
    private readonly ITeamRepositoryReads reads;
    private readonly IPullRequestLanguagesGateway languages;
    private readonly IContractCorrectionWording wording;
    private readonly IPullRequestForgeGateway forge;
    private readonly IAsyncDeliveryChecks checks;
    private readonly IContractChangeJournal journal;

    /// <summary>The time the forge call and the journal entry may take once the stop token was last checked.</summary>
    private static readonly TimeSpan ForgeWrites = TimeSpan.FromSeconds(30);

    public OpenContractCorrectionPullRequestUseCase(
        IContractCorrectionAnswers correct,
        IProposedCompatibility compatibility,
        ITeamRepositoryReads reads,
        IPullRequestLanguagesGateway languages,
        IContractCorrectionWording wording,
        IPullRequestForgeGateway forge,
        IAsyncDeliveryChecks checks,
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

    public async ValueTask<OpenedPullRequest> HandleAsync(OpenContractCorrectionPullRequestCommand command, CancellationToken cancellationToken)
    {
        var correction = await correct.CorrectAsync(command.TeamSpaceId, command.Contract, cancellationToken);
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
        // The forge call is the first write: it and the journal entry finish under a budget, so a stop cannot leave a pull
        // request the forge opened and the journal knows nothing of.
        using WriteBudget budget = WriteBudget.After(ForgeWrites, cancellationToken);
        var opened = await forge.OpenAsync(CorrectionPullRequests.Delivery(prepared, candidate, report), budget.Token);
        await ContractChangeTraces.TraceAsync(delivered => journal.RecordAsync(command.TeamSpaceId, delivered, budget.Token), journal.NotKept,
            journal.Now(), command.Author, new ChangedContract(ContractChange.Correction, prepared.Path), opened);
        return opened;
    }
}
