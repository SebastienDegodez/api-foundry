using System.Security.Cryptography;
using System.Text;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Proposal;

/// <summary>
/// Where the file mode keeps the automatic merge of a proposal and the lock the replicas hold it by:
/// <c>&lt;directory&gt;/&lt;team space&gt;/automatic-merges/&lt;SHA-256 of the proposal's id&gt;</c>, the name its proposal has beside it.
/// </summary>
internal static class AutomaticMergeFiles
{
    internal const string Suffix = ".json";

    private const string MergesFolder = "automatic-merges";

    internal static string DocumentOf(string directory, TeamSpaceId teamSpace, ProposalId proposal) => FileOf(directory, teamSpace, proposal, Suffix);

    internal static string LockOf(string directory, TeamSpaceId teamSpace, ProposalId proposal) => FileOf(directory, teamSpace, proposal, ".lock");

    /// <summary>The document of the merge of the proposal kept in <paramref name="proposalDocument"/>.</summary>
    internal static string DocumentBeside(string proposalDocument) =>
        Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(proposalDocument)!)!, MergesFolder, Path.GetFileName(proposalDocument));

    internal static string FolderOf(string team) => Path.Combine(team, MergesFolder);

    /// <summary>The team folder, its merges or the file is a link: it could be outside the store.</summary>
    internal static bool IsLinked(string file)
    {
        var merges = Path.GetDirectoryName(file)!;
        return StoreFiles.IsLink(file) || StoreFiles.IsLink(merges) || StoreFiles.IsLink(Path.GetDirectoryName(merges)!);
    }

    /// <summary>Deletes the document of a merge if there is one, never through a link.</summary>
    internal static void Forget(string document)
    {
        if (File.Exists(document) && !IsLinked(document))
        {
            File.Delete(document);
        }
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
            throw new IOException("The store of the automatic merges refuses a link: " + file);
        }
    }

    private static string FileOf(string directory, TeamSpaceId teamSpace, ProposalId proposal, string suffix) => Path.Combine(directory,
        teamSpace.Value, MergesFolder, Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(proposal.Value))) + suffix);
}
