using Foundry.Application.Design.Published;
using Foundry.Application.Proposal.Published;
using Foundry.Application.Shared;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="AcceptContractEvolutionCommand"/> (FR-204), for a person of the team that owns the API (<see cref="EvolutionsToDecide"/>): the
/// changes are made again in the file of the contract, in the repository of the team (<see cref="ContractFileNotFoundException"/>,
/// <see cref="EvolutionOutdatedException"/>, <see cref="ForgeRepositoryNotFoundException"/>), and the forge opens the pull request of that file
/// once the checks of E1.10 find no failure (<c>DeliveryBlockedException</c>). It is then journaled with the other changes of contracts (E1.13). The
/// contract in force changes once the pull request is merged, never before. When the forge has that branch already, from an acceptance Foundry could not
/// keep, its pull request is the one.
/// </summary>
public sealed class AcceptContractEvolutionUseCase(
    IContractEvolutionRepository evolutions,
    IEvolutionPullRequestContent content,
    IContractChangeSources sources,
    IPullRequestForgeGateway forge,
    IContractChangeJournal journal)
{
    /// <summary>The time the forge call and the writes that follow may take once the stop token was last checked.</summary>
    private static readonly TimeSpan ForgeWrites = TimeSpan.FromSeconds(30);

    public async Task HandleAsync(AcceptContractEvolutionCommand command, CancellationToken cancellationToken)
    {
        var (space, id, reviewer) = command;
        EvolutionsToDecide.RequireDecider(sources.User(), space);
        var evolution = EvolutionsToDecide.Of(await evolutions.AboutAsync(await content.OwnedByAsync(space, cancellationToken), cancellationToken), id, space, sources.User());
        var prepared = await PreparedAsync(command, evolution.File(), cancellationToken);
        var candidate = prepared.Candidate();
        var delivery = CorrectionPullRequests.Delivery(prepared, candidate, await sources.CheckAsync(candidate, cancellationToken)).For(id);
        using WriteBudget budget = WriteBudget.After(ForgeWrites, cancellationToken);
        var opened = await OpenedAsync(delivery, budget.Token);
        var now = journal.Now();
        evolution.Accept(new DecidingTeam(space, new DecisionStamp(reviewer, now)), new PullRequestAddress(opened.Address.ToString()));
        await evolutions.SaveAsync(evolution, budget.Token);
        await ContractChangeTraces.TraceAsync(delivered => journal.RecordAsync(space, delivered, budget.Token), journal.NotKept, now, reviewer,
            new ChangedContract(ContractChange.Evolution, prepared.Path), opened, new ContractChangeDelivered.OpenedBy(id.Value, id.Value, opened.Branch));
        await journal.PublishAsync(new PullRequestOpened(space, new PullRequestOrigin(PullRequestKind.ContractEvolution, evolution.File().Subject.Api.Name), delivery.Base(), opened), budget.Token);
    }

    private async Task<ContractCorrections.PreparedCorrection> PreparedAsync(AcceptContractEvolutionCommand command, EvolutionFile evolution, CancellationToken cancellationToken)
    {
        var (api, rationale) = evolution.Subject;
        var file = await content.FileOfAsync(command.TeamSpaceId, api, cancellationToken) ?? throw new ContractFileNotFoundException(api.Name);
        var (branch, path) = file.Place;
        if (!(await sources.SettingsOfAsync(command.TeamSpaceId, cancellationToken)).Reaches(branch.Repository, await sources.BoundToAsync(command.TeamSpaceId, cancellationToken)))
        {
            throw new ForgeRepositoryNotFoundException(branch);
        }

        var revised = file.Text.Once([.. rationale.Changes.Select(change => change.Edit)]) ?? throw new EvolutionOutdatedException(api.Name);
        return ContractCorrections.Prepared(
            new ContractCorrectionDraft(api.Name.Value, api, PublishedContractSources.Git, path.Value, branch, file.Text.Written, revised, []),
            await sources.ClassifyAsync(file.Text.Written, revised, cancellationToken),
            await sources.LanguageOfAsync(command.TeamSpaceId, cancellationToken),
            (language, _, compatibility) => new PullRequestText(content.Title(language, evolution.Subject), content.Body(language, evolution, command.Reviewer, compatibility)));
    }

    private async Task<OpenedPullRequest> OpenedAsync(PullRequestDelivery delivery, CancellationToken cancellationToken)
    {
        try
        {
            return await forge.OpenAsync(delivery, cancellationToken);
        }
        catch (PullRequestBranchExistsException)
        {
            if (await forge.AddressOfAsync(delivery.Base().Repository, delivery.Branch(), cancellationToken) is not { } address)
            {
                throw;
            }

            return new OpenedPullRequest(address, delivery.Branch());
        }
    }
}
