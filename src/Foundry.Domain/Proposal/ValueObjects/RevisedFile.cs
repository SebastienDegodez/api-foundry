using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// A file of the team folder revised by an edit, at its repository path (E5.3): what the pull request of a team
/// folder change carries. A revision that changes nothing is refused with <see cref="TeamFolderUnchanged"/>.
/// </summary>
public sealed partial record RevisedFile(DocumentPath Path, FileRevision Revision)
{
    private const int HashDigits = 8;

    public FileRevision Revision { get; } = Revision.ChangesNothing()
        ? throw new TeamFolderUnchangedException(Path)
        : Revision;

    public ProposedFiles Files()
    {
        return new ProposedFiles([new ProposedFile(Path.Value, Revision.Revised.Value)]);
    }

    public CommitFiles Commit()
    {
        return new CommitFiles(Files(), [new BaseFile(Path.Value, BlobId.Of(Revision.Current.Value))]);
    }

    public CheckResult SecretCheck(PullRequestText description)
    {
        return Checked(ContentChecks.SecretsInTeamFolder(Files(), description));
    }

    public CheckResult SecretCheckOfTestData(PullRequestText description)
    {
        return Checked(ContentChecks.SecretsInTestData(Files(), description));
    }

    private static CheckResult Checked(IReadOnlyList<CheckFinding> findings)
    {
        CheckResult check = new(DeliveryCheck.NoSecret, findings.ToValueList());
        if (check.Failed())
        {
            throw new DeliveryBlockedException(new CheckResults([check]));
        }

        return check;
    }

    public BranchName Branch()
    {
        string fileName = Path.Value[(Path.Value.LastIndexOf('/') + 1)..];
        string stem = OutsideBranchName().Replace(Extension().Replace(fileName, ""), "-");
        return new BranchName("foundry/" + stem + "-" + Digest()[..HashDigits]);
    }

    private string Digest()
    {
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(Revision.Revised.Value)));
    }

    [GeneratedRegex(@"\.[^.]*$")]
    private static partial Regex Extension();

    [GeneratedRegex("[^A-Za-z0-9_-]+")]
    private static partial Regex OutsideBranchName();
}
