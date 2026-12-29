using System.Globalization;
using System.Text;
using Foundry.Domain.Catalogue;
using Foundry.Infrastructure.JsonTrees;

namespace Foundry.Infrastructure.Forges;

/// <summary>The text of a file from what a forge answers: its bytes read in UTF-8, without the mark some editors begin a file with, and the date it writes in ISO-8601.</summary>
internal static class ForgeFileTexts
{
    private const char ByteOrderMark = '\uFEFF';

    public static RepositoryText Of(byte[] content, JsonTree date) => new(Encoding.UTF8.GetString(content).TrimStart(ByteOrderMark), InstantOf(date));

    private static DateTimeOffset? InstantOf(JsonTree date) =>
        DateTimeOffset.TryParse(date.AsText(string.Empty), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var instant) ? instant : null;
}
