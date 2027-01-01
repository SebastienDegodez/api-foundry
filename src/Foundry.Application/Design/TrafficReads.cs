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
    /// The table that binds the flows of the team to one of its own or common contracts (E2.4): its contracts read first,
    /// then the labels of the imports, then its mappings.
    /// </summary>
    internal async ValueTask<CorrespondenceTable> TableAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        var read = await TeamRestContracts.OfAsync(await Contracts(teamSpaceId, cancellationToken), Read, cancellationToken);
        var labels = await TrafficFlows.LabelsOfAsync(ImportedApis, cancellationToken);
        return TrafficFlows.TableOf(teamSpaceId, read.Owned(), labels.ByApi, (await Mappings(teamSpaceId, cancellationToken)).Flows);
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
        var mapped = (await Mappings(teamSpaceId, cancellationToken)).Flows;
        var table = TrafficFlows.TableOf(teamSpaceId, read.Owned(), labels.ByApi, mapped);
        return TrafficCalls.Assemble(read, table, exchanges, await Decisions(teamSpaceId, cancellationToken)) with
        {
            Mapped = mapped,
            MicrocksMayAnswerLater = labels.Refusal?.Configured ?? read.Unreached.Contains(TeamContract.Microcks),
        };
    }

    /// <summary>The candidates of the APIs of the team space, those of GraphQL after those of REST, as <paramref name="asked"/> reads their queries.</summary>
    internal async ValueTask<TrafficCandidateList> CandidatesAsync(
        TeamSpaceId teamSpaceId, Func<SentGraphQl, CallReading<AskedGraphQl>> asked, GraphQlTrafficReads graphQl, CancellationToken cancellationToken)
    {
        var observed = await ObservedAsync(teamSpaceId, cancellationToken);
        var rest = TrafficCandidates.Of(observed);
        var traffic = await graphQl.TrafficAsync(teamSpaceId, observed.Read, observed.Mapped, cancellationToken);
        return rest with { Apis = [.. rest.Apis, .. traffic.Candidates([.. observed.Exchanges.Select(found => found.Exchange)], asked)] };
    }
}
