using Foundry.Application.TeamSpace.Published;
using Foundry.Application.Shared.Proposal;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Test design's side of the Anti-Corruption Layer with Team context for the team's dictionaries (E1.1, story #55): the
/// dictionaries of the generation settings as rank 3 of the value resolution, and a proposal note
/// <c>UnusedDictionary</c> for each dictionary whose field the contract lacks.
/// </summary>
internal static class TeamDictionaryDrafts
{
    private const string UnusedDictionary = "UnusedDictionary";

    internal static TeamDictionaries Dictionaries(GenerationSettings settings, IDrawSource draws) =>
        new(
            settings.Seed,
            [.. settings.Dictionaries.Select(dictionary => new DictionaryFile(dictionary.Name, dictionary.Field, dictionary.Values))],
            draws);

    /// <summary>The promoted memory files of the generation settings as rank 4 of the value resolution (E4.2).</summary>
    internal static PromotedMemory Memory(GenerationSettings settings, IDrawSource draws) =>
        new(settings.Seed, settings.Memory.Select(file => new MemoryFile(file.Name, file.Field, file.Values)), draws);

    internal static ValueList<ProposalNoteDraft> UnusedIn(TeamDictionaries dictionaries, RestContract contract) =>
        [.. dictionaries.UnusedIn(contract).Select(Unused)];

    private static ProposalNoteDraft Unused(UnusedDictionaryTarget dictionary) => new(UnusedDictionary, new ValueList<string>(new[] { dictionary.File, dictionary.Field }));
}
