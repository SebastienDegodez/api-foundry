using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

/// <summary>
/// Read Model of Test design's open host service (E2.4, PRD §8): the OpenAPI document consolidated from the traffic of one
/// flow, as YAML text; the algorithms that made it; each operation with its calls and the fields <c>schema.inference v1</c>
/// deduced, required or optional with their counts, a type conflict flagged with each type and its count; the patterns
/// still to confirm, left out of the document (E2.12); the calls of the operations past the limit, left out; what the
/// inference did not read or write, by kind (<c>body</c>, <c>unreadable</c>, <c>field</c>, <c>status</c>, <c>name</c>,
/// <c>query-name</c>).
/// </summary>
public sealed record ConsolidatedContractViewModel(
    string Flow,
    ValueList<string> Algorithms,
    ValueList<ConsolidatedContractViewModel.OperationView> Operations,
    ValueList<ConsolidatedContractViewModel.PatternToConfirmView> ToConfirm,
    int LeftOut,
    ValueList<ConsolidatedContractViewModel.UnreadView> Unread,
    string Document)
{
    /// <summary>Whether the document has no operation: no pattern is confirmed yet.</summary>
    public bool Empty => Operations.Count == 0;

    /// <summary>One operation of the document: its method, path, calls and fields.</summary>
    public sealed record OperationView(string Method, string Path, int Calls, ValueList<InferredFieldView> Fields);

    /// <summary>
    /// One field of an operation: its place (<c>query</c>, <c>request</c>, <c>response 200</c>) and path
    /// (<c>customer.email</c>, <c>lines[].sku</c>), whether it is required, in how many of the enclosing objects it was
    /// present, each type it was seen with and how often, whether those types conflict.
    /// </summary>
    public sealed record InferredFieldView(string Place, string Path, bool Required, int Present, int Of, ValueList<TypeCountView> Types, bool Conflict);

    /// <summary>A type a field was seen with (<c>number</c>) and how often.</summary>
    public sealed record TypeCountView(string Type, int Count);

    /// <summary>What the inference did not read or did not write, by kind, and how many.</summary>
    public sealed record UnreadView(string Kind, int Count);

    /// <summary>A pattern still proposed, its calls left out of the document.</summary>
    public sealed record PatternToConfirmView(string Method, string Pattern, int Calls);
}
