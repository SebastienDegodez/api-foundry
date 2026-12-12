namespace Foundry.Domain.Proposal;

/// <summary>
/// Where a delivered example stands in Microcks (FR-104): not imported; imported, with or without a last test; or not yet
/// imported in a later version of its API that Microcks holds (Q1 of EP-001-S12).
/// </summary>
public enum MicrocksImport
{
    NotImported,
    Imported,
    NotYetInLaterVersion,
}

/// <summary>What a <see cref="MicrocksImport"/> tells.</summary>
public static class MicrocksImports
{
    /// <summary>The kebab-case code: <c>not-imported</c>, <c>imported</c>, <c>not-yet-in-later-version</c>.</summary>
    public static string Text(this MicrocksImport import) => EnumCodes.Kebab(import.ToString());

    /// <summary>The import of this code; <see cref="ArgumentOutOfRangeException"/> for a code no import writes.</summary>
    public static MicrocksImport WithText(string text)
    {
        // Stryker disable once String : exception message
        return Enum.GetValues<MicrocksImport>().Cast<MicrocksImport?>().FirstOrDefault(import => import!.Value.Text() == text)
            ?? throw new ArgumentOutOfRangeException(nameof(text), text, "not an import in Microcks");
    }
}
