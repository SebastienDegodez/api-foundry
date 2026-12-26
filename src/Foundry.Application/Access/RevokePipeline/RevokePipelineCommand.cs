using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>Command: stops trusting the pipeline of this repository with the contract of this API (EP-007), under an identifier the entry point gives.</summary>
public sealed record RevokePipelineCommand(RoleDecisionId Id, PipelineAccess Access);
