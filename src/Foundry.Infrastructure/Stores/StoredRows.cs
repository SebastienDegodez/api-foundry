using Foundry.Application.Shared;

namespace Foundry.Infrastructure.Stores;

/// <summary>
/// Reads the JSON line or document a row of a database of the instance's state keeps, SQLite or PostgreSQL alike: a text
/// it cannot read (written by a later version) is told to <c>skipped</c>, after what it is, and read as nothing, so that
/// one unreadable row never hides the others.
/// </summary>
internal static class StoredRows
{
    /// <param name="text">The text of the row.</param>
    /// <param name="read">What the text keeps; it throws when the text cannot be read.</param>
    /// <param name="skipped">Told why the text was skipped.</param>
    /// <param name="what">What the text is, opening the reason told to <paramref name="skipped"/>.</param>
    internal static T? ReadOrSkip<T>(string text, Func<string, T?> read, Action<string> skipped, string what)
        where T : class
    {
        try
        {
            return read(text);
        }
        catch (Exception unreadable) when (!StoreFiles.IsFatal(unreadable))
        {
            skipped(Printable.Of(what + unreadable.Message));
            return null;
        }
    }
}
