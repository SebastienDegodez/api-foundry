using Foundry.Application.Proposal.Published;
using Foundry.Application.Shared;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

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
/// The user must be one who may change the team space (<see cref="IUserAuthorization.RequireChange(TeamSpaceId)"/>, A2.2).
/// The command returns nothing: the entry point reads the opening back with <see cref="RetrieveOpenedContractCorrectionQuery"/>, by the same identifier.
/// </summary>
public sealed class OpenContractCorrectionPullRequestUseCase
{
    private readonly IContractCorrectionAnswers correct;
    private readonly IContractChangeSources sources;
    private readonly IContractCorrectionWording wording;
    private readonly IPullRequestForgeGateway forge;
    private readonly IContractChangeJournal journal;

    /// <summary>The time the forge call, the journal entry and the event may take once the stop token was last checked.</summary>
    private static readonly TimeSpan ForgeWrites = TimeSpan.FromSeconds(30);

    public OpenContractCorrectionPullRequestUseCase(
        IContractCorrectionAnswers correct,
        IContractChangeSources sources,
        IContractCorrectionWording wording,
        IPullRequestForgeGateway forge,
        IContractChangeJournal journal)
    {
        this.correct = correct;
        this.sources = sources;
        this.wording = wording;
        this.forge = forge;
        this.journal = journal;
    }

    public async Task HandleAsync(OpenContractCorrectionPullRequestCommand command, CancellationToken cancellationToken)
    {
        sources.User().RequireReviewer();
        sources.User().RequireChange(command.TeamSpaceId);
        var correction = await correct.CorrectAsync(command.TeamSpaceId, command.Correction.Contract, cancellationToken);
        var prepared = ContractCorrections.Prepared(
            correction,
            await sources.ClassifyAsync(correction.Current, correction.Revised, cancellationToken),
            await sources.LanguageOfAsync(command.TeamSpaceId, cancellationToken),
            (language, drafted, classified) => new PullRequestText(
                wording.Title(language, drafted.Path),
                wording.Body(language, command.Author.Name, drafted, classified)));
        var reaches = (await sources.SettingsOfAsync(command.TeamSpaceId, cancellationToken))
            .Reaches(CorrectionPullRequests.BaseOf(prepared).Repository, await sources.BoundToAsync(command.TeamSpaceId, cancellationToken));
        CorrectionPullRequests.Admitted(prepared, command.Correction.Previewed, reaches);
        var candidate = prepared.Candidate();
        var report = await sources.CheckAsync(candidate, cancellationToken);
        // The forge call is the first write: it and the journal entry finish under a budget, so a stop cannot leave a pull
        // request the forge opened and the journal knows nothing of.
        using WriteBudget budget = WriteBudget.After(ForgeWrites, cancellationToken);
        var delivery = CorrectionPullRequests.Delivery(prepared, candidate, report);
        var opened = await forge.OpenAsync(delivery, budget.Token);
        await ContractChangeTraces.TraceAsync(delivered => journal.RecordAsync(command.TeamSpaceId, delivered, budget.Token), journal.NotKept,
            journal.Now(), command.Author, new ChangedContract(ContractChange.Correction, prepared.Path), opened,
            new ContractChangeDelivered.OpenedBy(command.Correction.Subject, command.Correction.Previewed, delivery.Branch()));
        await journal.PublishAsync(new PullRequestOpened(command.TeamSpaceId, new PullRequestOrigin(PullRequestKind.ContractCorrection, null), delivery.Base(), opened), budget.Token);
    }
}
