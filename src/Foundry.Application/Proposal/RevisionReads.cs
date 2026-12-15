using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.Proposal;

/// <summary>
/// The async reads of a dictionary revision, held as functions so that no port is held (an async state machine that took
/// the port would hold it): the text of a dictionary and how a generation reads it. Reads only.
/// </summary>
internal sealed record DictionaryReads(
    Func<TeamSpaceId, DictionaryName, CancellationToken, ValueTask<string?>> Text,
    Func<DictionaryName, string, CancellationToken, ValueTask<TeamDictionary>> Read)
{
    /// <summary>The reads of these sources, each given as its method.</summary>
    internal static DictionaryReads Of(ITeamFolderRevisionSources sources) => new(sources.DictionaryTextAsync, sources.ReadDictionaryAsync);
}

/// <summary>
/// The async reads of a configuration revision, held as functions so that no port is held: the text of
/// <c>.foundry/config.yaml</c> and how Foundry reads it at run time. Reads only.
/// </summary>
internal sealed record ConfigurationReads(
    Func<TeamSpaceId, CancellationToken, ValueTask<string?>> Text,
    Func<string, CancellationToken, ValueTask<ConfiguredSettings>> Read)
{
    /// <summary>The reads of these sources, each given as its method.</summary>
    internal static ConfigurationReads Of(ITeamFolderRevisionSources sources) => new(sources.ConfigurationTextOfAsync, sources.ReadConfigurationAsync);
}

/// <summary>
/// The async reads of a memory promotion, held as functions so that no port is held: the memory files, the text of one, the
/// team's memory and how a generation reads a dictionary. Reads only.
/// </summary>
internal sealed record MemoryReads(
    Func<TeamSpaceId, CancellationToken, ValueTask<IReadOnlyList<TeamDictionary>>> Files,
    Func<TeamSpaceId, CancellationToken, ValueTask<TeamMemory>> Remembered,
    Func<TeamSpaceId, DictionaryName, CancellationToken, ValueTask<string?>> Text,
    Func<DictionaryName, string, CancellationToken, ValueTask<TeamDictionary>> Read)
{
    /// <summary>The reads of these sources, each given as its method.</summary>
    internal static MemoryReads Of(ITeamFolderRevisionSources sources) =>
        new(sources.ReadMemoryAsync, sources.MemoryAsync, sources.MemoryTextAsync, sources.ReadDictionaryAsync);
}
