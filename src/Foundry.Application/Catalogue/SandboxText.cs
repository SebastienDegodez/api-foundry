using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>A file Foundry wants in the sandbox repository: its path and its text.</summary>
public sealed record SandboxText(string Path, string Text)
{
    /// <summary>The same as the repository names it.</summary>
    public SandboxFile File() => new(Path, BlobId.Of(Text));
}

/// <summary>
/// The workflow Foundry proposes to the sandbox repository (FR-604): its CI, which checks a pull request, then imports the mocks
/// into Microcks and removes those that are no longer there.
/// </summary>
public sealed record SandboxWorkflow(IReadOnlyList<SandboxText> Files)
{
    /// <summary>The file the forge runs: once it is on the default branch, the repository serves the mocks.</summary>
    public const string Path = ".github/workflows/foundry-mocks.yml";

    /// <summary>The name of the check of a pull request, as the forge reports it.</summary>
    public const string Check = "foundry-mocks";

    private const int PrintLength = 12;

    /// <summary>The branch that proposes these very files: a pull request a person closed is not opened again for the same ones.</summary>
    public BranchName Branch() => new("foundry/workflow-" + PartnerMockPrint.Of(string.Concat(Files.Select(file => file.File().Blob.Value))).Digest[..PrintLength]);
}
