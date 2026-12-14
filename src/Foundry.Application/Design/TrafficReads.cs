using Foundry.Application.Shared.Design;
using Foundry.Application.TeamSpace.Published;
using Foundry.Application.Traffic.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// The async reads of <see cref="ITrafficDesignSources"/>, held as functions so that no port is held (an async state machine
/// that took the port would hold it): what a team space observed, read in the order the sync listing reads it, then handed
/// to the pure statics (<see cref="FieldDivergenceLists"/>, <see cref="TrafficCandidates"/>, <see cref="TrafficCalls"/>)
/// that decide. Reads only.
/// </summary>
internal sealed record TrafficReads(
    Func<TeamSpaceId, CancellationToken, ValueTask<TeamContracts>> Contracts,
    Func<ContractDocument, CancellationToken, ValueTask<RestContract>> Read,
    Func<CancellationToken, ValueTask<IReadOnlyList<ImportedApi>>> ImportedApis,
    Func<TeamSpaceId, CancellationToken, ValueTask<MappedFlows>> Mappings,
    Func<TeamSpaceId, CancellationToken, ValueTask<IReadOnlyList<ObservedExchange>>> Exchanges,
    Func<TeamSpaceId, CancellationToken, ValueTask<IReadOnlyList<PathPatternDecided>>> Decisions)
{
    /// <summary>The reads of these sources, each given as its method.</summary>
    internal static TrafficReads Of(ITrafficDesignSources sources) =>
        new(sources.ContractsAsync, sources.ReadAsync, sources.ImportedApisAsync, sources.MappingsAsync, sources.ExchangesAsync, sources.DecisionsAsync);

    /// <summary>
    /// The API one of the team's own or common contracts a rule binds that flow to, none when it is unmatched (E2.4): its
    /// contracts read first, then the labels of the imports, then its mappings.
    /// </summary>
    internal async ValueTask<ApiIdentity?> BindingOfAsync(TeamSpaceId teamSpaceId, FlowName flow, CancellationToken cancellationToken)
    {
        var read = await TeamRestContracts.OfAsync(await Contracts(teamSpaceId, cancellationToken), Read, cancellationToken);
        var labels = await TrafficFlows.LabelsOfAsync(ImportedApis, cancellationToken);
        var mapped = (await Mappings(teamSpaceId, cancellationToken)).Flows;
        return TrafficFlows.TableOf(teamSpaceId, read, labels, mapped).Bind(flow)?.Api;
    }

    /// <summary>The divergences the team space lists: its exchanges read first, then its contracts, its table, the path decisions last.</summary>
    internal async ValueTask<FieldDivergenceListViewModel> ListedAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        FieldDivergenceLists.Listed(teamSpaceId, await ObservedAsync(teamSpaceId, cancellationToken));

    /// <summary>What the team space observed: its exchanges, its contracts, its table, then its path decisions.</summary>
    internal async ValueTask<TrafficCalls.Observed> ObservedAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        await ObservedAsync(teamSpaceId, await Exchanges(teamSpaceId, cancellationToken), cancellationToken);

    /// <summary>What the team space observed of these exchanges, its contracts and its table read after them.</summary>
    internal async ValueTask<TrafficCalls.Observed> ObservedAsync(
        TeamSpaceId teamSpaceId, IReadOnlyList<ObservedExchange> exchanges, CancellationToken cancellationToken)
    {
        var read = await TeamRestContracts.OfAsync(await Contracts(teamSpaceId, cancellationToken), Read, cancellationToken);
        var labels = await TrafficFlows.LabelsOfAsync(ImportedApis, cancellationToken);
        var table = TrafficFlows.TableOf(teamSpaceId, read, labels, (await Mappings(teamSpaceId, cancellationToken)).Flows);
        return TrafficCalls.Assemble(read, table, exchanges, await Decisions(teamSpaceId, cancellationToken));
    }
}
