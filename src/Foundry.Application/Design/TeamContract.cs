using Foundry.Application.Design.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>A contract found for a team space: its source (<c>microcks</c>, <c>git</c>), artifact, text and owner.</summary>
public sealed record TeamContract(string Source, string Artifact, string Content, ApiOwner Owner)
{
    public const string Microcks = PublishedContractSources.Microcks;
    public const string Git = PublishedContractSources.Git;
}
