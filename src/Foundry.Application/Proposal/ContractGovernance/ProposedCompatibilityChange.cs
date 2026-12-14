namespace Foundry.Application.Proposal;

/// <summary>
/// One change of a proposed contract (E1.14), as Proposal shows it: its operation (<c>POST /orders</c>), its part
/// (<c>request</c>, the response status, or empty), its location under that part, its kind, its value, its sign
/// (<c>removed</c>) and its verdict (<c>breaking</c>), all text.
/// </summary>
public sealed record ProposedCompatibilityChange(
    string Operation,
    string Part,
    IReadOnlyList<string> Location,
    string Kind,
    string Value,
    string Sign,
    string Verdict);
