using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Read model: a proposed contract whole: its flow, when it was proposed, its state and, once decided, who decided and
/// when; each operation with its fields and their types; the OpenAPI document. Structure only, never a value observed in
/// the traffic (NFR-02).
/// </summary>
public sealed record ProposedContractViewModel(
    string Id,
    string Flow,
    DateTimeOffset ProposedAt,
    Decision State,
    string? DecidedBy,
    DateTimeOffset? DecidedAt,
    ValueList<ProposedOperationView> Operations,
    string Document);

/// <summary>Read model: one operation of a proposed contract, its method, path, calls and fields.</summary>
public sealed record ProposedOperationView(string Method, string Path, int Calls, ValueList<ProposedFieldView> Fields);

/// <summary>
/// Read model: one field of an operation: its place (<c>request</c>, <c>response 202</c>), its path, whether it is
/// required and the types it was seen with.
/// </summary>
public sealed record ProposedFieldView(string Place, string Path, bool Required, ValueList<string> Types);
