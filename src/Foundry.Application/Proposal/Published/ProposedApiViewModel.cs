using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal.Published;

/// <summary>
/// Published language: a contract proposed from the traffic of a flow without a contract, as any internal team may read it
/// (FR-107, NFR-02): the flow (the name of the API), the team space that received it, the version of its document, when it
/// was proposed, the state of its review and when it was decided, and its shape: its operations with their fields and
/// types. Never the reason of a decision, never who decided, never the calls counted.
/// </summary>
public sealed record ProposedApiViewModel(
    string Api,
    TeamSpaceId TeamSpace,
    string Version,
    DateTimeOffset ProposedAt,
    ProposedApiState State,
    DateTimeOffset? DecidedAt,
    ValueList<ProposedApiOperation> Operations);

/// <summary>The state of the review of a proposed contract: pending a decision, accepted or rejected (E1.13).</summary>
public enum ProposedApiState
{
    Pending,
    Accepted,
    Rejected,
}

/// <summary>One operation of a proposed contract: its method, its path and its fields.</summary>
public sealed record ProposedApiOperation(string Method, string Path, ValueList<ProposedApiField> Fields);

/// <summary>One field of an operation: its place (<c>request</c>, <c>response 201</c>), its path, whether it is required and its types.</summary>
public sealed record ProposedApiField(string Place, string Path, bool Required, ValueList<string> Types);
