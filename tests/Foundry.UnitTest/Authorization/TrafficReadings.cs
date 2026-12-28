using Foundry.Application.Traffic;
using Foundry.Application.Traffic.Published;

namespace Foundry.UnitTest.Authorization;

/// <summary>The readings of Traffic observation, by the name the feature gives them.</summary>
internal static class TrafficReadings
{
    public static IReadOnlyDictionary<string, Reading> ByName { get; } = new Dictionary<string, Reading>(StringComparer.Ordinal)
    {
        ["les échanges observés"] = (ports, space, user, token) =>
            new ListObservedExchangesUseCase(ports.Of<IObservedTraffic>(), user)
                .ListAsync(space, token),
    };
}
