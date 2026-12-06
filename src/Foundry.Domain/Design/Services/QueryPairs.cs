namespace Foundry.Domain.Design;

/// <summary>
/// The one reading of an observed query (§11 Données): its pairs, scanned once by their separator without any
/// expression, each raw name and raw value as written, an empty pair skipped; what is decoded, and whether a value is
/// read at all, is its reader's choice.
/// </summary>
internal static class QueryPairs
{
    private const char Pairs = '&';
    private const char EqualsSign = '=';

    internal static void ForEach(string query, Action<string, string> reader)
    {
        int start = 0;
        while (start >= 0)
        {
            int end = query.IndexOf(Pairs, start);
            Read(end < 0 ? query[start..] : query[start..end], reader);
            start = end < 0 ? end : end + 1;
        }
    }

    private static void Read(string pair, Action<string, string> reader)
    {
        if (pair.Length == 0)
        {
            return;
        }

        int equals = pair.IndexOf(EqualsSign, StringComparison.Ordinal);
        if (equals < 0)
        {
            reader(pair, "");
            return;
        }

        reader(pair[..equals], pair[(equals + 1)..]);
    }
}
