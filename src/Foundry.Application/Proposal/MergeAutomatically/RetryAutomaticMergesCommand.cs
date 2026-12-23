using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Command: the team's rule of automatic merge tries again, in every team space, each merge awaiting the forge (E4.3).</summary>
public sealed record RetryAutomaticMergesCommand(PassId PassId);
