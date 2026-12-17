using System.Text;
using System.Text.Json;
using Foundry.Application.TeamSpace;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// The lines of the memory journal as the databases keep them, the very JSON lines the file mode appends
/// (<see cref="FileMemoryJournal"/>), shared by the SQLite and PostgreSQL adapters so that every mode reads the same.
/// </summary>
internal static class StoredMemoryLines
{
    /// <summary>The line of an entry, stamped with the time it is kept.</summary>
    internal static string LineOf(MemoryEntry entry, string author, DateTimeOffset at) =>
        JsonSerializer.Serialize(MemoryLine.Of(entry, author, at), MemoryLineJson.Default.MemoryLine);

    /// <summary>
    /// Refuses a discard beyond the room of the discards of its team space: the bytes held, then the line and its end of
    /// line, at most <see cref="FileMemoryJournal.MostDiscards"/>.
    /// </summary>
    /// <exception cref="TeamMemoryFullException">The discard does not fit.</exception>
    internal static void RefuseBeyondTheRoom(TeamSpaceId teamSpaceId, long held, string line)
    {
        if (held + Encoding.UTF8.GetByteCount(line) + 1 > FileMemoryJournal.MostDiscards)
        {
            throw new TeamMemoryFullException(teamSpaceId);
        }
    }

    /// <summary>The memory of these lines, those it cannot read, or whose field or value is out of bounds, skipped and told.</summary>
    internal static TeamMemory MemoryOf(IEnumerable<string> lines, Action<string> skipped) =>
        new(new ValueList<MemoryEntry>([.. lines.Select(line => StoredRows.ReadOrSkip(line, EntryOf, skipped,
            // Stryker disable once String : log text; the call itself is the tested "skipped and told" contract
            "Skipped an unreadable entry of the memory journal of the database: "))
            .OfType<MemoryEntry>()]));

    private static MemoryEntry EntryOf(string line) =>
        JsonSerializer.Deserialize(line, MemoryLineJson.Default.MemoryLine)?.Entry()
            // Stryker disable once String : exception message, the row is skipped and the text only goes to the log
            ?? throw new FormatException("A field or a value out of the bounds of the memory");
}
