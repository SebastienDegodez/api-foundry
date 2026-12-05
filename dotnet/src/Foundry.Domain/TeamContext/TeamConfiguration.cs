using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// What a team's <c>.foundry/config.yaml</c> sets: its generation preferences, its seed, when it has one, and its
/// examples mode, and the language of its pull requests (E1.7, E1.16, PRD §10).
/// </summary>
public sealed record TeamConfiguration(GenerationPreferences Generation, PullRequestLanguage PullRequestLanguage)
{
    public TeamConfiguration(Seed? seed, PullRequestLanguage pullRequestLanguage, ExamplesMode examples)
        : this(new GenerationPreferences(seed, examples), pullRequestLanguage)
    {
    }

    /// <summary>A configuration that names no examples mode: complete examples.</summary>
    public TeamConfiguration(Seed? seed, PullRequestLanguage pullRequestLanguage)
        : this(seed, pullRequestLanguage, ExamplesMode.Complete)
    {
    }

    /// <summary>Its seed, when it has one (E1.7).</summary>
    public Seed? Seed => Generation.Seed;

    /// <summary>Its examples mode (E1.16).</summary>
    public ExamplesMode Examples => Generation.Examples;

    /// <summary>The seed a generation draws from; refused with <see cref="SeedMissingException"/> when the configuration has none (E1.7).</summary>
    public Seed GenerationSeed() => Generation.GenerationSeed();
}
