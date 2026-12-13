using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// A contract proposed from traffic, as the catalogue receives it (EP-001-S15, FR-107, NFR-02): the flow, the team space that
/// received it, the version of its document, when it was proposed, the state of its review and when it was decided, and its
/// operations. Public facts only: never the reason of a decision, never who decided.
/// </summary>
public sealed record ProposedApiRecord(
    string Api,
    TeamSpaceId TeamSpace,
    string Version,
    DateTimeOffset ProposedAt,
    ProposalReviewState State,
    DateTimeOffset? DecidedAt,
    IReadOnlyList<ProposedOperationRecord> Operations);

/// <summary>One operation of a proposed contract: its method, its path and its fields.</summary>
public sealed record ProposedOperationRecord(string Method, string Path, IReadOnlyList<ProposedFieldRecord> Fields);

/// <summary>One field of an operation: its place, its path, whether it is required and its types.</summary>
public sealed record ProposedFieldRecord(string Place, string Path, bool Required, IReadOnlyList<string> Types);
