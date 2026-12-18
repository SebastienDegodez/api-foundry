using System.Security.Cryptography;
using System.Text;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The identifier of the migration guide of one breaking change of a version proposed (FR-304): the first sixteen
/// hexadecimal digits of the SHA-256 of the API, the pull request, the print of the shape proposed, the operation and the
/// change. A new head that changes the shape proposed gives new guides, to review again.
/// </summary>
public sealed record MigrationGuideId(string Text)
{
    private const int Digits = 16;

    /// <summary>The identifier of the guide of this change of this comparison.</summary>
    public static MigrationGuideId Of(VersionComparison comparison, NamedChange change)
    {
        var parts = comparison.Fingerprint().Concat(change.Fingerprint());
        var digest = SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\0', parts)));
        return new(Convert.ToHexStringLower(digest)[..Digits]);
    }
}
