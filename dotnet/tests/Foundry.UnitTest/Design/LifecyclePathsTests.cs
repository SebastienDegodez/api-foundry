using System.Text.RegularExpressions;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The paths of a lifecycle (E3.5): from each start, the described transitions followed in order without visiting a state
/// twice, and the bounds of the search. Port of LifecyclePathsTest.java.
/// </summary>
public sealed partial class LifecyclePathsTests
{
    private static readonly EnumeratedField Status = new("status", ["PENDING", "PAID", "SHIPPED", "CANCELLED"]);
    private static readonly WorkflowSource Source = new("order-api", "../order-api-2.0.yaml");
    private static readonly WorkflowOperation Change = Operation("POST /orders/{orderId}/events", "change", [Status]);

    [Fact]
    public void EachPathFollowsTheTransitionsInOrderWithoutVisitingAStateTwice()
    {
        var paths = Paths(
            ["PENDING", "PAID"],
            Described("PENDING", "PAID"),
            Described("PAID", "SHIPPED"),
            Described("PAID", "PENDING"),
            Described("PENDING", "CANCELLED"),
            Described("SHIPPED", "PAID"));

        Assert.Equal(
            [["PENDING", "PAID", "SHIPPED"], ["PENDING", "CANCELLED"], ["PAID", "SHIPPED"], ["PAID", "PENDING", "CANCELLED"]],
            States(paths));
        Assert.Equal(new WorkflowOmission("path", 0), paths.Omission);
    }

    [Fact]
    public void AStartNoTransitionLeavesGivesNoPath()
    {
        var paths = Paths(["SHIPPED"], Described("PENDING", "PAID"));

        Assert.Empty(paths.Paths);
        Assert.Equal(new WorkflowOmission("path", 0), paths.Omission);
    }

    [Fact]
    public void AtMostTwentyPaths()
    {
        Assert.Equal(new WorkflowOmission("path", 0), Fan(20).Omission);
        var paths = Fan(21);
        Assert.Equal(PathSearch.MostPaths, paths.Paths.Count);
        Assert.Equal(new WorkflowOmission("path", 1), paths.Omission);
    }

    [Fact]
    public void AtMostNineteenTransitionsAPath()
    {
        Assert.Equal(new WorkflowOmission("path", 0), Chain(19).Omission);
        var paths = Chain(20);
        Assert.Equal([PathSearch.MostTransitions], paths.Paths.Select(path => path.Transitions.Count));
        Assert.Equal(new WorkflowOmission("path", 1), paths.Omission);
    }

    [Fact]
    public void AtMostOneThousandTransitionsTriedALifecycle()
    {
        var complete = Enumerable.Range(0, 40)
            .SelectMany(from => Enumerable.Range(0, 40).Where(to => to != from).Select(to => Described("S" + from, "S" + to)))
            .ToArray();

        var paths = Paths(["S0"], complete);

        Assert.True(paths.Paths.Count <= PathSearch.MostPaths);
        Assert.Equal(new WorkflowOmission("path", 1), paths.Omission);
    }

    [Fact]
    public void APathKnowsItsStatesItsStepsAndTheirTexts()
    {
        var path = LifecyclePath.From(new LifecycleStart("PENDING", Change)).Then(Described("PENDING", "PAID"));

        Assert.True(path.Moves());
        Assert.False(LifecyclePath.From(new LifecycleStart("PENDING", Change)).Moves());
        Assert.True(path.Visits("PENDING"));
        Assert.False(path.Visits("SHIPPED"));
        Assert.Equal("PAID", path.End());
        Assert.Equal(["PENDING", "PENDING → PAID"], path.Texts());
        Assert.Equal(["PENDING", "PAID"], path.Steps(new StateField(Status)).Select(step => step.Captures["status"]));
    }

    [Fact]
    public void ASearchBudgetRefusesPastItsStepsAndSaysSo()
    {
        var budget = new SearchBudget(2);
        Assert.True(budget.Spend());
        Assert.True(budget.Spend());
        Assert.False(budget.Exhausted());
        Assert.False(budget.Spend());
        Assert.True(budget.Exhausted());
        Assert.False(budget.Spend());
    }

    [Fact]
    public void TheFirstTransitionOfEachPairOfStatesAndTheFirstStartOfEachStateWin()
    {
        var other = Operation("POST /orders/{orderId}/other", "other", [Status]);
        var transitions = new DescribedTransitions([Described("PENDING", "PAID"), new DescribedTransition(Transition("PENDING", "PAID"), other)]);
        var starts = new LifecycleStarts([new LifecycleStart("PENDING", Change), new LifecycleStart("PENDING", other)]);

        Assert.Equal([Change], transitions.Transitions.Select(described => described.Operation));
        Assert.Equal([Change], starts.Starts.Select(start => start.Operation));
        Assert.Equal("PENDING → PAID", Transition("PENDING", "PAID").Text());
    }

    private static LifecyclePaths Fan(int branches) =>
        Paths(["S"], Enumerable.Range(0, branches).Select(index => Described("S", "A" + index)).ToArray());

    private static LifecyclePaths Chain(int transitions) =>
        Paths(["S0"], Enumerable.Range(0, transitions).Select(index => Described("S" + index, "S" + (index + 1))).ToArray());

    private static LifecyclePaths Paths(IReadOnlyList<string> starts, params DescribedTransition[] transitions) =>
        new LifecycleGraph(
            new LifecycleStarts(starts.Select(state => new LifecycleStart(state, Change))),
            new DescribedTransitions(transitions)).Paths();

    private static DescribedTransition Described(string from, string to) => new(Transition(from, to), Change);

    private static List<IReadOnlyList<string>> States(LifecyclePaths paths) => [.. paths.Paths.Select(path => path.States())];

    /// <summary>Contracts as <c>state.transitions v1</c> reads them (E3.5): the operation of LifecycleContracts.java, without examples nor links.</summary>
    private static WorkflowOperation Operation(string key, string identifier, IReadOnlyList<EnumeratedField> fields) =>
        new(
            new OperationKey(key),
            new OperationFacts(
                new OperationAddress(
                    identifier,
                    new DeclaredParameters([.. PathParameter().Matches(key).Select(match => new DeclaredParameter(match.Groups[1].Value, ParameterPlace.Path))])),
                new OperationBehaviour(
                    new OperationAnswer(
                        new SuccessStatus(key.StartsWith("POST /orders ", StringComparison.Ordinal) ? 201 : 200),
                        new AnswerTerms(new EnumeratedFields([.. fields]), new ContractLinks([]))),
                    new NamedExamples([]))));

    private static StateTransition Transition(string from, string to) => new(from, to);

    [GeneratedRegex("\\{([^}]+)}")]
    private static partial Regex PathParameter();
}
