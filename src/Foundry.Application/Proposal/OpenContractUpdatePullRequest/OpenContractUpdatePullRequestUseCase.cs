using Foundry.Application.Proposal.Published;
using Foundry.Application.Shared;
using Foundry.Domain.Access;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="OpenContractUpdatePullRequestCommand"/> (E2.10, E2.13, principle 1): the contract is updated to its
/// traffic again and opened as any contract correction is: only onto the repository and branch it was read from, which the
/// team space allows (E2.4, §11 Isolation), only with the digest previewed (<see cref="ContractCorrectionOutdatedException"/>),
/// only when something changes (<see cref="ContractCorrectionEmptyException"/>), only once the checks of E1.10 find no
/// failure (<c>DeliveryBlockedException</c>). A person opens it; Foundry never does by itself.
/// The user must be one who may change the team space (<see cref="IUserAuthorization.RequireChange(TeamSpaceId)"/>, A2.2).
/// The command returns nothing: the entry point reads the opening back with <see cref="RetrieveOpenedContractUpdateQuery"/>, by the same identifier.
/// </summary>
public sealed class OpenContractUpdatePullRequestUseCase
{
    private readonly IContractTrafficUpdates update;
    private readonly IContractChangeSources sources;
    private readonly IContractUpdateWording wording;
    private readonly IPullRequestForgeGateway forge;
    private readonly IContractChangeJournal journal;

    /// <summary>The time the forge call, the journal entry and the event may take once the stop token was last checked.</summary>
    private static readonly TimeSpan ForgeWrites = TimeSpan.FromSeconds(30);

    public OpenContractUpdatePullRequestUseCase(
        IContractTrafficUpdates update,
        IContractChangeSources sources,
        IContractUpdateWording wording,
        IPullRequestForgeGateway forge,
        IContractChangeJournal journal)
    {
        this.update = update;
        this.sources = sources;
        this.wording = wording;
        this.forge = forge;
        this.journal = journal;
    }

    public async Task HandleAsync(OpenContractUpdatePullRequestCommand command, CancellationToken cancellationToken)
    {
        sources.User().RequireTokenPermission(TokenAbility.Proposal);
        sources.User().RequireChange(command.TeamSpaceId);
        var correction = await update.UpdateAsync(command.TeamSpaceId, command.Update.Api, cancellationToken);
        var prepared = ContractCorrections.Prepared(
            correction,
            await sources.ClassifyAsync(correction.Current, correction.Revised, cancellationToken),
            await sources.LanguageOfAsync(command.TeamSpaceId, cancellationToken),
            (language, drafted, classified) => new PullRequestText(
                wording.Title(language, drafted.Path),
                wording.Body(language, command.Author.Name, drafted, classified)));
        var reaches = (await sources.SettingsOfAsync(command.TeamSpaceId, cancellationToken))
            .Reaches(CorrectionPullRequests.BaseOf(prepared).Repository, await sources.BoundToAsync(command.TeamSpaceId, cancellationToken));
        CorrectionPullRequests.Admitted(prepared, command.Update.Previewed, reaches);
        var candidate = prepared.Candidate();
        var report = await sources.CheckAsync(candidate, cancellationToken);
        // The forge call is the first write: it and the journal entry finish under a budget, so a stop cannot leave a pull
        // request the forge opened and the journal knows nothing of.
        using WriteBudget budget = WriteBudget.After(ForgeWrites, cancellationToken);
        var delivery = CorrectionPullRequests.Delivery(prepared, candidate, report);
        var opened = await forge.OpenAsync(delivery, budget.Token);
        await ContractChangeTraces.TraceAsync(delivered => journal.RecordAsync(command.TeamSpaceId, delivered, budget.Token), journal.NotKept,
            journal.Now(), command.Author, new ChangedContract(ContractChange.Update, prepared.Path), opened,
            new ContractChangeDelivered.OpenedBy(command.Update.Subject, command.Update.Previewed, delivery.Branch()));
        await journal.PublishAsync(new PullRequestOpened(delivery.Branch().Value, opened.Address.ToString()), budget.Token);
    }
}
