using Foundry.Application.Catalogue;

namespace Foundry.UnitTest.Authorization;

/// <summary>The readings of the catalogue, by the name the feature gives them.</summary>
internal static class CatalogueReadings
{
    public static IReadOnlyDictionary<string, Reading> ByName { get; } = new Dictionary<string, Reading>(StringComparer.Ordinal)
    {
        ["les annonces aux consommateurs"] = (ports, space, user, token) =>
            new ReadConsumerNoticesUseCase(ports.Of<IKeptConsumerNoticesGateway>(), user)
                .HandleAsync(new ReadConsumerNoticesQuery(space), token),
    };
}
