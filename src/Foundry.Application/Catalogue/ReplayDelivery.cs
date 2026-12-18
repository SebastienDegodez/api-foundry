using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// What a replay pull request delivers (FR-302): the pull request that proposes the version, the version replayed and the version in force its examples come from, the owner
/// of the API (whose team writes the pull request in its language), the verified examples of the version in force to write
/// as examples of the version replayed, and how many verified examples were left out because the new version removes their
/// operation (Q1).
/// </summary>
public sealed record ReplayDelivery(PullRequestKey ProposedBy, ApiIdentity Replayed, ApiVersion InForce, ApiOwner Owner, IReadOnlyList<ReplayableExample> Examples, int Withdrawn);
