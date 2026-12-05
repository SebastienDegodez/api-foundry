using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// The files of a pull request's one commit (E1.5, E5.3), and the files its base must hold as they were when the
/// change was computed: none for an approved snapshot, the revised file for a team folder change.
/// </summary>
public sealed record CommitFiles(ProposedFiles Files, ValueList<BaseFile> Expected)
{
    public static CommitFiles Of(ProposedFiles files)
    {
        return new CommitFiles(files, []);
    }
}
