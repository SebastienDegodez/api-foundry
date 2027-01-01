using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The queries and the mutations of a GraphQL API, in contract order: at least one. Microcks keeps the examples of a query and of a
/// mutation of the same name together, so what is told apart is told among both.
/// </summary>
public sealed class GraphQlCalls
{
    /// <summary>What the examples of one generation may hold in all, their queries included: the checks refuse a larger file.</summary>
    internal const long Characters = ExampleBudget.Characters;

    private const string MutationPrefix = "mutation ";

    private readonly IReadOnlyList<IGraphQlCall> calls;

    public GraphQlCalls(IReadOnlyList<IGraphQlCall> calls)
    {
        if (calls.Count == 0)
        {
            throw new ContractWithoutOperationException();
        }

        this.calls = [.. calls];
    }

    internal IReadOnlyList<OperationKey> Operations() => [.. calls.Select(call => call.Key)];

    internal IEnumerable<string> FieldNames() => calls.SelectMany(call => call.FieldNames());

    /// <summary>The classes of the calls clients made (E2.3, E2.16); one of an operation the mock does not serve, or the schema does not have, is in none.</summary>
    internal ObservedCases CasesFor(IEnumerable<ObservedGraphQl> observed)
    {
        var cases = new ObservedCases();
        var served = calls.OfType<GraphQlCall>().ToDictionary(call => call.Key);
        foreach (var (asked, request) in observed)
        {
            served.GetValueOrDefault(asked.Call.Operation)?.Observe(asked, request, cases);
        }

        return cases;
    }

    /// <summary>
    /// What is designed for each call, in contract order: of two examples of the same arguments the first alone, as the mock would
    /// never give the other; those past <see cref="Characters"/> left out, a nominal one last; each operation whose examples the
    /// mock does not all give told with a notice.
    /// </summary>
    internal ExampleDesign Design(Func<ContractOperation, ExampleDesign> techniques)
    {
        var designed = ExampleDesign.Joined(calls.Select(call => call.Design(techniques)));
        var distinct = designed.Examples.Stream().GroupBy(Compared).Select(same => same.First()).ToHashSet<Example>(ReferenceEqualityComparer.Instance);
        var within = Within([.. designed.Examples.Stream().Where(distinct.Contains)]);
        IReadOnlyList<Example> kept = [.. designed.Examples.Stream().Where(within.Contains)];
        var byName = kept.ToLookup(example => example.Operation().InExamplesFile());
        var operations = Operations().ToHashSet();
        return new ExampleDesign(
            new ExampleSet([.. kept.Select(example => Named(example, operations))]),
            [.. designed.Gaps(), .. designed.Examples.Stream().Where(example => !within.Contains(example))
                .Select(example => Left(example, distinct.Contains(example) ? GapReason.TooManyExamples : GapReason.SameArguments)).Distinct()],
            [.. calls.Where(call => HidesOne(call, byName[call.Key.InExamplesFile()])).Select(call => new DesignNotice(call.Key, DesignNoticeReason.MockAnswersFirstExample))]);
    }

    /// <summary>What tells an example apart for the mock: the name of the operation and its arguments.</summary>
    private static (string Name, string Arguments) Compared(Example example) =>
        (example.Operation().InExamplesFile(), GraphQlAnswering.Compared(JsonMembers.Of(example.Request().Body!.Json).Member("variables")));

    /// <summary>The examples that hold within the bound, the nominal ones counted first.</summary>
    private static HashSet<Example> Within(IReadOnlyList<Example> examples)
    {
        var left = Characters;
        return examples.OrderBy(example => example.Technique() == Technique.Nominal ? 0 : 1)
            .Where(example => (left -= example.Exchange().Characters()) >= 0)
            .ToHashSet<Example>(ReferenceEqualityComparer.Instance);
    }

    private static CoverageGap Left(Example example, GapReason reason) => new(example.Operation(), string.Empty, example.Label(), reason);

    /// <summary>Whether the mock always gives the first example of that name and another one of the operation is delivered.</summary>
    private static bool HidesOne(IGraphQlCall call, IEnumerable<Example> sameName) =>
        !call.IsChosenByArguments && sameName.Skip(1).Any(example => example.Operation() == call.Key);

    /// <summary>The example under a name the file holds once: a mutation named as a query shares its place there.</summary>
    private static Example Named(Example example, HashSet<OperationKey> operations) =>
        example.Operation() == OperationKey.OfGraphQl(example.Operation().InExamplesFile(), mutation: true)
        && operations.Contains(OperationKey.OfGraphQl(example.Operation().InExamplesFile(), mutation: false))
            ? new Example(new ExampleKey(example.Operation(), new ExampleName(MutationPrefix + example.Name())), example.Label(), example.Exchange(), example.Values())
            : example;
}
