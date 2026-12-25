using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Command: an administrator declares the sandbox repository of the instance (FR-604), under an identifier the entry point gives, by the name of their identity.</summary>
public sealed record DeclareSandboxRepositoryCommand(SandboxDeclarationId Id, RepositoryName Repository, PartnerDecider By);
