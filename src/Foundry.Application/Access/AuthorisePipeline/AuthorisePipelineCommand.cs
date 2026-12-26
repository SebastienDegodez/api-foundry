using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>Command: trusts the pipeline of this repository with the contract of this API (EP-007), under an identifier the entry point gives.</summary>
public sealed record AuthorisePipelineCommand(RoleDecisionId Id, PipelineAccess Access);
