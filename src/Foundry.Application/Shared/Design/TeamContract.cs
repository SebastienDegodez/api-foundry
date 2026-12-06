using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

/// <summary>A contract found for a team space: its source (<c>microcks</c>, <c>git</c>), artifact, text and owner.</summary>
public sealed record TeamContract(string Source, string Artifact, string Content, ApiOwner Owner)
{
    public const string Microcks = "microcks";
    public const string Git = "git";
}
