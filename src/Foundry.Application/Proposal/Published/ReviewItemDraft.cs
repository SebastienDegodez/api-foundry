using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal.Published;

/// <summary>
/// Published record: an item submitted for a human decision, with the technique and the versioned algorithm that
/// produced it, its values and their origins and what its producer reports about them (E1.8, E1.12), the scenario it
/// comes from, if any (E1.3), and the observed calls it stands for, if any (E2.16).
/// </summary>
public sealed record ReviewItemDraft(
    OperationKey Operation,
    string ItemName,
    string Technique,
    AlgorithmReference? Algorithm,
    ValueList<ValueDraft> Values,
    ValueList<NoteDraft> Notes,
    ScenarioDraft? Scenario,
    string? Severity,
    int? ObservedCalls)
{
    /// <summary>An item that stands for no observed call.</summary>
    public ReviewItemDraft(
        OperationKey operation,
        string itemName,
        string technique,
        AlgorithmReference? algorithm,
        ValueList<ValueDraft> values,
        ValueList<NoteDraft> notes,
        ScenarioDraft? scenario,
        string? severity)
        : this(operation, itemName, technique, algorithm, values, notes, scenario, severity, null)
    {
    }

    /// <summary>An item whose producer names no severity: <c>compatible</c> (E1.20).</summary>
    public ReviewItemDraft(
        OperationKey operation,
        string itemName,
        string technique,
        AlgorithmReference? algorithm,
        ValueList<ValueDraft> values,
        ValueList<NoteDraft> notes,
        ScenarioDraft? scenario)
        : this(operation, itemName, technique, algorithm, values, notes, scenario, null)
    {
    }

    /// <summary>An item no scenario produced.</summary>
    public ReviewItemDraft(
        OperationKey operation,
        string itemName,
        string technique,
        AlgorithmReference? algorithm,
        ValueList<ValueDraft> values,
        ValueList<NoteDraft> notes)
        : this(operation, itemName, technique, algorithm, values, notes, null)
    {
    }

    /// <summary>An item whose technique runs no catalogue algorithm and traces no value.</summary>
    public ReviewItemDraft(OperationKey operation, string itemName, string technique)
        : this(operation, itemName, technique, null)
    {
    }

    /// <summary>An item whose producer traces no value.</summary>
    public ReviewItemDraft(OperationKey operation, string itemName, string technique, AlgorithmReference? algorithm)
        : this(operation, itemName, technique, algorithm, [], [])
    {
    }

    /// <summary>The same item, standing for that many observed calls (E2.16).</summary>
    public ReviewItemDraft Observing(int calls)
    {
        return this with { ObservedCalls = calls };
    }
}
