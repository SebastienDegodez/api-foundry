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

    internal static IReadOnlyList<Overload> TooHeavy(CallableOperations operations)
    {
        var sent = operations.All.Select(operation => (operation.Place, Body: operation.Call().Input.Body)).Where(one => one.Body?.IsTooHeavy() is true)
            .OrderByDescending(one => one.Body!.Fields).ThenByDescending(one => one.Body!.Levels);
        var lists = operations.All.Select(operation => (operation.Place, List: operation.ReadsAList())).Where(one => one.List is not null)
            .OrderByDescending(one => one.List!.Tokens()).ToList();
        (string Correction, IEnumerable<HeavyOperation> Operations)[] lines =
        [
            (LightenSends, sent.Select(one => new HeavyOperation(one.Place.Written(), new OperationLoad(one.Body, null)))),
            (WriteMaximum, lists.Where(one => one.List!.HasNoMaximum()).Select(one => new HeavyOperation(one.Place.Written(), new OperationLoad(null, one.List)))),
            (LowerMaximum, lists.Where(one => one.List!.HasTooLongPages()).Select(one => new HeavyOperation(one.Place.Written(), new OperationLoad(null, one.List)))),
        ];
        return [.. lines.Select(line => new Overload(line.Correction, HeavyOperations.Of([.. line.Operations]))).Where(line => line.Where.Count > 0)];
    }
}
