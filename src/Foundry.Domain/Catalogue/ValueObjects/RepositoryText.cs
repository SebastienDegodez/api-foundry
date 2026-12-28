using System.Text;

namespace Foundry.Domain.Catalogue;

/// <summary>What a team wrote in a file, as it is, and when it last changed; no date when the forge tells none.</summary>
public sealed record RepositoryText(string Written, DateTimeOffset? ChangedAt)
{
    /// <summary>The most kilobytes of a file that is kept.</summary>
    public const int LongestKilobytes = 200;

    internal const long Longest = LongestKilobytes * 1024L;

    internal bool IsTooLong() => Encoding.UTF8.GetByteCount(Written) > Longest;
}
