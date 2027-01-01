using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The dispatchers of an API (#626): the rule deduced for each operation of the contract from its generated examples, those the
/// folder of the API already delivers taken as they are there (a merge never replaces them), and what that folder already holds. A rule is written when Microcks needs it (AC-01), when every example is
/// reached (AC-05) and when no APIMetadata file of the API already fixes the operation's dispatcher, which is kept (AC-07).
/// </summary>
public sealed class DispatchPlan(IReadOnlyList<DeducedDispatch> deduced, ApiMetadataFolder folder)
{
    public static DispatchPlan Of(RestContract contract, ExampleSet examples, ApiMetadataFolder folder) =>
        new([.. contract.OperationKeys().Select(key => InTheMock(contract.Operation(key)!, examples, folder)).Select(DispatchDeduction.Of).OfType<DeducedDispatch>()], folder);

    /// <summary>
    /// The same for the methods of a gRPC service: the mock reads their requests as protobuf sends them, any example is told from the first, and
    /// their scripts are whole functions.
    /// </summary>
    internal static DispatchPlan OfMethods(IEnumerable<GrpcMethod> methods, ExampleSet examples, ApiMetadataFolder folder) =>
        new([.. methods.Select(method => DispatchDeduction.Of(method.OnTheWire(InTheMock(method.Operation, examples, folder)))).OfType<DeducedDispatch>().Select(dispatch => dispatch.AsFunction())], folder);

    private static OperationExamples InTheMock(ContractOperation operation, ExampleSet examples, ApiMetadataFolder folder) =>
        folder.InTheMock(operation, [.. examples.Stream().Where(example => example.Operation() == operation.Operation)]);

    /// <summary>The rules to write, in contract order.</summary>
    public IReadOnlyList<DeducedDispatch> Written() =>
        [.. deduced.Where(dispatch => dispatch.Needed() && !dispatch.Unreachable().Any() && FixedFor(dispatch) is null)];

    /// <summary>The design without the examples left out of the mock, which no file may hold (#965).</summary>
    public ExampleDesign Delivered(ExampleDesign design)
    {
        var leftOut = deduced.SelectMany(dispatch => dispatch.LeftOut().Select(example => new ExampleKey(dispatch.Operation(), example.Example))).ToHashSet();
        return design.Keeping(example => !leftOut.Contains(example.Key()));
    }

    /// <summary>Each example of an operation its own request does not reach, those left out of the mock included, in contract order.</summary>
    public IEnumerable<(OperationKey Operation, UnreachableExample Example)> Unreachable() =>
        deduced.SelectMany(dispatch => dispatch.Unreachable().Concat(dispatch.LeftOut()).Select(example => (dispatch.Operation(), example)));

    /// <summary>The dispatchers already fixed for an operation whose rule Microcks would need: kept, never replaced.</summary>
    public IReadOnlyList<FixedDispatcher> Kept() =>
        [.. deduced.Where(dispatch => dispatch.Needed()).Select(FixedFor).OfType<FixedDispatcher>()];

    private FixedDispatcher? FixedFor(DeducedDispatch dispatch) =>
        folder.FixedDispatchers().FirstOrDefault(found => found.Operation == dispatch.Operation());
}
