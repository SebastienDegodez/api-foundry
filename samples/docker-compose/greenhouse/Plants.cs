using System.Collections.Concurrent;

namespace Greenhouse;

/// <summary>The plants of the greenhouse, in memory, seeded with four plants. The fern was never given a species.</summary>
public sealed class Plants
{
    private readonly ConcurrentDictionary<int, Plant> plants = new(new Dictionary<int, Plant>
    {
        [1] = new(1, "Basil", "Ocimum basilicum", "growing", 0.42m),
        [2] = new(2, "Tomato", "Solanum lycopersicum", "flowering", 0.55m),
        [3] = new(3, "Fern", null, "ready", 0.71m),
        [4] = new(4, "Mint", "Mentha spicata", "seedling", 0.38m),
    });
    private readonly TimeProvider clock;
    private int lastId = 4;

    public Plants(TimeProvider clock) => this.clock = clock;

    public IReadOnlyList<Plant> All() => [.. plants.Values.OrderBy(plant => plant.Id)];

    public Plant? Find(int id) => plants.GetValueOrDefault(id);

    public Plant Plant(string name, string? species)
    {
        var plant = new Plant(Interlocked.Increment(ref lastId), name, species, "seedling", 0.30m);
        plants[plant.Id] = plant;
        return plant;
    }

    public Watering? Water(int id, decimal liters)
    {
        if (Find(id) is not { } plant)
        {
            return null;
        }
        plants[id] = plant with { Moisture = Math.Min(1m, plant.Moisture + liters / 10) };
        return new Watering(id, liters, clock.GetUtcNow());
    }
}

public sealed record Plant(int Id, string Name, string? Species, string Status, decimal Moisture);

public sealed record Watering(int PlantId, decimal Liters, DateTimeOffset WateredAt);
