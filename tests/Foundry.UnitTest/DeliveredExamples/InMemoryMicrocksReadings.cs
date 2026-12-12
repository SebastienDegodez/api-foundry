using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.DeliveredExamples;

/// <summary>In-memory store of the last reading of Microcks of each team space (internal gateway, in-memory by policy).</summary>
internal sealed class InMemoryMicrocksReadings : IMicrocksReadingStoreGateway
{
    private readonly Dictionary<TeamSpaceId, MicrocksReading> readings = [];

    public void Write(TeamSpaceId teamSpaceId, MicrocksReading reading) => readings[teamSpaceId] = reading;

    public MicrocksReading? Read(TeamSpaceId teamSpaceId) => readings.GetValueOrDefault(teamSpaceId);
}
