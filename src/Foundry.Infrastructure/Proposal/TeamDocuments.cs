using System.Security.Cryptography;
using System.Text;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Proposal;

/// <summary>
/// The documents the file mode keeps one by one in a folder of a team space, <c>&lt;directory&gt;/&lt;team space&gt;/&lt;folder&gt;/&lt;SHA-256 of the
/// identifier&gt;</c>: whatever the identifier holds, its document is in that folder, and never reached through a link.
/// </summary>
internal static class TeamDocuments
{
    internal static string FileOf(string directory, TeamSpaceId teamSpace, string folder, string id) =>
        Path.Combine(directory, teamSpace.Value, folder, Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(id))));

    /// <summary>The team folder, the folder of the documents or the file is a link: it could be outside the store.</summary>
    internal static bool IsLinked(string file)
    {
        var folder = Path.GetDirectoryName(file)!;
        return StoreFiles.IsLink(file) || StoreFiles.IsLink(folder) || StoreFiles.IsLink(Path.GetDirectoryName(folder)!);
    }

    /// <summary>Creates the folder of a file about to be written, refusing a link.</summary>
    internal static void Prepare(string file)
    {
        RefuseLinks(file);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        RefuseLinks(file);
    }

    private static void RefuseLinks(string file)
    {
        if (IsLinked(file))
        {
            // Stryker disable once String : exception message, read by no behaviour (Sebastien, 2026-12-06)
            throw new IOException("The store refuses a link: " + file);
        }
    }
}
