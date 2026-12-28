using Foundry.Domain.ContractScores.Contract;

namespace Foundry.Domain.ContractScores.Grid;

/// <summary>
/// What a contract makes an agent write or read, and that is too heavy for it: an alert, that gives and takes no point. One line for
/// each correction, always in the same order, whatever the API; its operations, the heaviest first. The thresholds and
/// their proof are in <c>docs/domain/event-model/contract-score/grid.md</c>.
/// </summary>
internal static class AgentLoads
{
    internal const string LightenSends = "lighten-sends";
    internal const string WriteMaximum = "write-maximum";
    internal const string LowerMaximum = "lower-maximum";

    internal static IReadOnlyList<Overload> TooHeavy(CallableOperations operations) =>
    [
        .. Line(LightenSends, operations.All.SelectMany(HeavySend).OrderByDescending(heavy => heavy.Load.Sent?.Fields).ThenByDescending(heavy => heavy.Load.Sent?.Levels)),
        .. Line(WriteMaximum, Lists(operations, list => list.HasNoMaximum())),
        .. Line(LowerMaximum, Lists(operations, list => list.HasTooLongPages())),
    ];

    private static IEnumerable<HeavyOperation> HeavySend(CallableOperation operation) =>
        operation.Call().Input.Body is { } body && body.IsTooHeavy() ? [new HeavyOperation(operation.Place.Written(), new OperationLoad(body, null))] : [];

    private static IEnumerable<HeavyOperation> Lists(CallableOperations operations, Func<ReadList, bool> tooHeavy) => operations.All
        .SelectMany(operation => HeavyList(operation, tooHeavy))
        .OrderByDescending(heavy => heavy.Load.Read?.Tokens());

    private static IEnumerable<HeavyOperation> HeavyList(CallableOperation operation, Func<ReadList, bool> tooHeavy) =>
        operation.ReadsAList() is { } list && tooHeavy(list) ? [new HeavyOperation(operation.Place.Written(), new OperationLoad(null, list))] : [];

    /// <summary>The line of a correction; none when no operation needs it.</summary>
    private static IEnumerable<Overload> Line(string correction, IEnumerable<HeavyOperation> operations) =>
        HeavyOperations.Of([.. operations]) is { Count: > 0 } where ? [new Overload(correction, where)] : [];
}
