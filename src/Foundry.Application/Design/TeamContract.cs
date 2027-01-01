using Foundry.Application.Design.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>A contract found for a team space: its source (<c>microcks</c>, <c>git</c>), artifact, text and owner.</summary>
public sealed record TeamContract(string Source, string Artifact, string Content, ApiOwner Owner)
{
    /// <summary>The API Microcks holds under this contract; none for a file of a repository, whose API is known once it is read.</summary>
    public ApiName? Imported { get; init; }

    public const string Microcks = PublishedContractSources.Microcks;
    public const string Git = PublishedContractSources.Git;
}
