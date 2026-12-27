using Foundry.Application.Design;
using Foundry.Domain.Design;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// The stores of what the divergences are counted from, in the storage of the instance: the traffic counts of each replica and the
/// decisions of the team spaces, each told to the function given when it skips a document or a line it cannot read.
/// </summary>
internal sealed record TrafficRecords(
    Func<Action<string>, IReplicaTrafficCountsRepository> Counts,
    Func<Action<string>, IDivergenceDecisionJournalGateway> Decisions);
