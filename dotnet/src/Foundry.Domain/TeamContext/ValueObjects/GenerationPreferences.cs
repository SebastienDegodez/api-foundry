using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>How a team's examples are generated: its seed, when it has one, and its examples mode (E1.7, E1.16, PRD §10).</summary>
public sealed record GenerationPreferences(Seed? Seed, ExamplesMode Examples)
{
    /// <summary>The seed a generation draws from; refused with <see cref="SeedMissingException"/> when none is set (E1.7).</summary>
    internal Seed GenerationSeed() => Seed ?? throw new SeedMissingException();
}
