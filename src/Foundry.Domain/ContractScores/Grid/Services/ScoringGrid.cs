using Foundry.Domain.ContractScores.Contract;

namespace Foundry.Domain.ContractScores.Grid;

/// <summary>
/// The grid every contract is scored with: one for the whole instance, no team changes it. An API one calls and an API of
/// events are not judged on the same criteria (<see cref="CallGrid"/>, <see cref="EventGrid"/>), but share the families, the
/// statuses and the version. Each criterion, its reason and its proof are in
/// <c>docs/domain/event-model/contract-score/grid.md</c>. A change of a criterion or of its worth takes a new
/// <see cref="Version"/>, so that every contract is scored again.
/// </summary>
public static class ScoringGrid
{
    /// <summary>The version of the grid a score is kept with.</summary>
    public const int Version = 9;

    /// <summary>
    /// What each version added, the first one first. Until the grid is frozen a criterion may change; the versions that can no
    /// longer be replayed are then told by <see cref="Replays"/>.
    /// </summary>
    private static readonly IReadOnlyList<IReadOnlyList<string>> Added =
    [
        [GridLimit.BrokenReference.Limit.Reason, .. CallGrid.Added[0]],
        .. CallGrid.Added.Skip(1),
        [.. EventGrid.Grid.Criteria.Select(criterion => criterion.Name.Code)],
        CallGrid.AddedAfterTheEvents,
        [], // The same criteria: every contract is scored again to tell what is too heavy for an agent.
        CallGrid.AddedForTheAgents,
    ];

    /// <summary>The criteria of the grid in force, by their code.</summary>
    internal static readonly IReadOnlyDictionary<string, CriterionFamily> Families =
        CallGrid.Grid.Audiences.Counted().Concat(EventGrid.Grid.Audiences.Counted()).ToDictionary(criterion => criterion.Code, criterion => criterion.Family);

    /// <summary>The score of this contract, for the agents and for the humans.</summary>
    public static ContractScore Score(ContractToScore contract) => Appraise(contract).Score;

    /// <summary>The score of this contract by the grid of its sort, and what to do to improve it (<see cref="Grid{TDeclared}.Appraise"/>).</summary>
    public static ContractAppraisal Appraise(ContractToScore contract) => Appraise(contract, Version);

    /// <summary>Whether a contract gets from this version the points it had then: not from the two that gave a bonus.</summary>
    internal static bool Replays(int version) => version is not (3 or 4);

    /// <summary>The same, by this version of the grid.</summary>
    internal static ContractAppraisal Appraise(ContractToScore contract, int version)
    {
        var release = new GridRelease(Added.Take(version).SelectMany(codes => codes).ToHashSet(StringComparer.Ordinal));
        return contract.Declared switch
        {
            DeclaredContract calls => CallGrid.Grid.Appraise(calls, contract.HasBrokenReference, release).Alerting(AgentLoads.TooHeavy(calls.Use.Calls.Operations)),
            EventContract events => EventGrid.Grid.Appraise(events, contract.HasBrokenReference, release),
            _ => throw new ArgumentOutOfRangeException(nameof(contract), contract.Declared, null),
        };
    }

    /// <summary>The family of the criterion of this code; none for a code the grid in force does not hold.</summary>
    public static CriterionFamily? FamilyOf(string code) => Families.TryGetValue(code, out var family) ? family : null;
}
