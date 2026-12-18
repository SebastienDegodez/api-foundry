using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// What a replay pull request delivers (FR-302): the pull request that proposes the version, the version replayed and the
/// version in force its examples come from, the owner of the API (whose team writes the pull request in its language), and
/// the examples it writes with the number left out (Q1).
/// </summary>
public sealed record ReplayDelivery(PullRequestKey ProposedBy, ApiIdentity Replayed, ApiVersion InForce, ApiOwner Owner, ReplayedExamples Examples);
