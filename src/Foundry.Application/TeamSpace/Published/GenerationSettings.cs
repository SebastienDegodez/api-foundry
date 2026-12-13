using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace.Published;

/// <summary>
/// Published read model: the seed a generation draws from, its examples mode and the language of the team space
/// (<c>fr</c>, <c>en</c>), its dictionaries (E1.1), the files of its promoted memory, rank 4 (E4.2) and the algorithms
/// it switched off (E1.12).
/// </summary>
public sealed record GenerationSettings(
    Seed Seed,
    ExamplesMode Examples,
    string Language,
    ValueList<DictionaryValues> Dictionaries,
    ValueList<DictionaryValues> Memory,
    DisabledAlgorithms Disabled)
{
    /// <summary>The settings of a team space that switched no algorithm off.</summary>
    public GenerationSettings(
        Seed seed, ExamplesMode examples, string language, ValueList<DictionaryValues> dictionaries, ValueList<DictionaryValues> memory)
        : this(seed, examples, language, dictionaries, memory, DisabledAlgorithms.None())
    {
    }

    /// <summary>The settings of a team space without promoted memory.</summary>
    public GenerationSettings(Seed seed, ExamplesMode examples, string language, ValueList<DictionaryValues> dictionaries)
        : this(seed, examples, language, dictionaries, [])
    {
    }

    /// <summary>The settings of a team space without dictionary.</summary>
    public GenerationSettings(Seed seed, ExamplesMode examples, string language)
        : this(seed, examples, language, [])
    {
    }
}
