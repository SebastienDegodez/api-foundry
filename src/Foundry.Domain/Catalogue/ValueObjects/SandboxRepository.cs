using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The sandbox repository of the instance (FR-604): the git repository, held by the platform, whose CI imports the mocks of
/// the partner companies into Microcks; who declared it, and when.
/// </summary>
public sealed record SandboxRepository(RepositoryName Name, PartnerDecisionTrace Trace);

/// <summary>The identifier of a declaration of the sandbox repository, given by the entry point.</summary>
public sealed record SandboxDeclarationId(Guid Value)
{
    public string Text => Value.ToString("D");
}
