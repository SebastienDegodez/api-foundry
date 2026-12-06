using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Read model of <see cref="ListFieldDivergencesUseCase"/> (E2.9, E2.11): the algorithm that classifies, its rule
/// catalogue, the divergences of each API the team space owns or shares, operation by operation, and the contract sources
/// that did not answer. No score, no verdict (principle 7).
/// </summary>
public sealed record FieldDivergenceListViewModel(
    string Algorithm,
    ValueList<FieldDivergenceListViewModel.RuleView> Rules,
    ValueList<FieldDivergenceListViewModel.ApiDivergences> Apis,
    ValueList<string> Unreached)
{
    /// <summary>One rule of the catalogue: its impact and its level (E2.11).</summary>
    public sealed record RuleView(string Rule, string Impact, string Level);

    /// <summary>The operations of one API whose calls diverge from its contract, and where that contract was read.</summary>
    public sealed record ApiDivergences(
        string ApiName, string ApiVersion, string Source, string Artifact, ValueList<OperationDivergences> Operations);

    /// <summary>
    /// One operation observed: its calls, the worst impact of its divergences, the divergences listed, those beyond the
    /// bound, the calls not read and the names not listed.
    /// </summary>
    public sealed record OperationDivergences(
        string Operation, int Calls, string Impact, ValueList<DivergenceView> Divergences, int Unlisted, int UnreadCalls, int UnnamedFields);

    /// <summary>
    /// One divergence: where it is (<c>request</c> or a status, its location and field), the rule that found it with its
    /// impact and level, the calls concerned of those judged, what the contract declares, the values named and those not,
    /// and its evidence traces.
    /// </summary>
    public sealed record DivergenceView(
        string Part,
        string Location,
        string Field,
        string Rule,
        string Impact,
        string Level,
        int Calls,
        int Of,
        DeclaredView? Declared,
        ValueList<ValueView> Values,
        int OtherValues,
        int WithheldValues,
        ValueList<string> Evidence,
        int UnlistedEvidence);

    /// <summary>What the contract declares of the field: required, its type, its format and at most 10 enumerated values, as JSON.</summary>
    public sealed record DeclaredView(bool Required, string Type, string Format, ValueList<string> Enumeration);

    /// <summary>One value named, as JSON, and the calls that gave it.</summary>
    public sealed record ValueView(string Value, int Calls);
}
