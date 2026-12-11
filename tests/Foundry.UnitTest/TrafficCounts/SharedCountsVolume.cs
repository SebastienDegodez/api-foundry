using Foundry.Application.Design;
using Foundry.Domain.Design;

namespace Foundry.UnitTest.TrafficCounts;

/// <summary>
/// The volume the replicas share, in memory: the counts each replica keeps and their sum the projector writes. It
/// outlives every replica, as the shared volume outlives a restart; the traffic a replica keeps in memory never reaches
/// it. Its members are those of the two ports, which come with the counts they keep (DELIVER); the file adapters are proven
/// by the integration tests.
/// </summary>
internal sealed class SharedCountsVolume : IReplicaTrafficCountsRepository, ISummedTrafficCountsGateway;
