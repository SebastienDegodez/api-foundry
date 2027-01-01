using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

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

    /// <summary>Deletes the document of a merge if there is one, never through a link.</summary>
    internal static void Forget(string document)
    {
        if (File.Exists(document) && !TeamDocuments.IsLinked(document))
        {
            File.Delete(document);
        }
    }

    private static string FileOf(string directory, TeamSpaceId teamSpace, ProposalId proposal, string suffix) =>
        TeamDocuments.FileOf(directory, teamSpace, MergesFolder, proposal.Value) + suffix;
}
