namespace Foundry.Application.Shared.ContractCompatibility;

/// <summary>
/// One change of a proposed contract (E1.14): its operation (<c>POST /orders</c>), its part (<c>request</c>, the
/// response status, or empty for the operation itself), its location under that part (<c>body</c>, <c>customer</c>,
/// <c>email</c>), its kind (<c>enum-value</c>), its value (<c>PAID</c>), its sign (<c>removed</c>) and its verdict
/// (<c>breaking</c>).
/// </summary>
public sealed record CompatibilityChangeViewModel(
    string Operation,
    string Part,
    IReadOnlyList<string> Location,
    string Kind,
    string Value,
    string Sign,
    string Verdict);
