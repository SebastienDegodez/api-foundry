using Foundry.Application.Proposal;

namespace Foundry.Api.Proposals;

/// <summary>
/// A proposed contract whole (FR-107): its id, its flow, when it was proposed (ISO-8601, UTC), its state (<c>pending</c>,
/// <c>accepted</c>, <c>rejected</c>) and, once decided, who decided and when; each operation with its method, path pattern,
/// calls and fields (place, path, whether required, the types seen), and the OpenAPI document. Structure only, never a value
/// observed in the traffic (NFR-02).
/// </summary>
internal sealed record ProposedContractView(
    string Id,
    string Flow,
    string ProposedAt,
    string State,
    string? DecidedBy,
    string? DecidedAt,
    IReadOnlyList<ProposedContractView.ProposedOperationView> Operations,
    string Document)
{
    internal sealed record ProposedOperationView(string Method, string Path, int Calls, IReadOnlyList<ProposedFieldView> Fields);

    internal sealed record ProposedFieldView(string Place, string Path, bool Required, IReadOnlyList<string> Types);

    public static ProposedContractView Of(ProposedContractViewModel contract) => new(
        contract.Id,
        contract.Flow,
        DecisionHistoryView.InstantText(contract.ProposedAt),
        EnumText.Lower(contract.State),
        contract.DecidedBy,
        contract.DecidedAt is { } decidedAt ? DecisionHistoryView.InstantText(decidedAt) : null,
        [.. contract.Operations.Select(operation => new ProposedOperationView(operation.Method, operation.Path, operation.Calls,
            [.. operation.Fields.Select(field => new ProposedFieldView(field.Place, field.Path, field.Required, [.. field.Types]))]))],
        contract.Document);
}

/// <summary>The body of a rejection: the reason, none when absent or blank.</summary>
internal sealed record ProposedContractRejection(string? Reason);
