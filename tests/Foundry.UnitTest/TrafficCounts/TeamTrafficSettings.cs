using Foundry.Application.Design;
using Foundry.Application.Traffic;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;

namespace Foundry.UnitTest.TrafficCounts;

/// <summary>What each team's <c>.foundry/config.yaml</c> sets for its traffic: its retention, the standard body attributes, reception on.</summary>
internal sealed class TeamTrafficSettings : ITrafficSettings, ITrafficRetention
{
    public ValueTask<TrafficSettings> SettingsOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(SettingsOf(teamSpaceId));

    public ValueTask<ReceptionSwitch> ReceptionOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult<ReceptionSwitch>(ReceptionSwitch.On);

    public ValueTask<RetentionPeriod> RetentionOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(retentions.GetValueOrDefault(teamSpaceId) ?? RetentionPeriod.DefaultPeriod());

    private readonly Dictionary<TeamSpaceId, RetentionPeriod> retentions = [];

    public void Keep(TeamSpaceId teamSpaceId, long days) => retentions[teamSpaceId] = RetentionPeriod.OfDays(days);

    private TrafficSettings SettingsOf(TeamSpaceId teamSpaceId) =>
        new(BodyAttributes.Standard(), retentions.GetValueOrDefault(teamSpaceId) ?? RetentionPeriod.DefaultPeriod());
}
