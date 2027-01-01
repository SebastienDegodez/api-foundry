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
    private const string MutationRoot = "Mutation";
    private const string OfSchema = "__";

    private readonly IReadOnlyList<IGraphQlCall> calls;
    private readonly AnswerTypes types;

    public GraphQlCalls(IReadOnlyList<IGraphQlCall> calls, AnswerTypes types)
    {
        if (calls.Count == 0)
        {
            throw new ContractWithoutOperationException();
        }

        this.calls = [.. calls];
        this.types = types;
    }

    internal IReadOnlyList<OperationKey> Operations() => [.. calls.Select(call => call.Key)];

    internal IEnumerable<string> FieldNames() => calls.SelectMany(call => call.FieldNames());

    /// <summary>
    /// The classes of the calls clients made (E2.3, E2.16), and why each call that gives no example does not: the first of the reasons
    /// its fields give.
    /// </summary>
    internal ReadGraphQl CasesFor(IEnumerable<ObservedGraphQl> observed)
    {
        var served = calls.OfType<GraphQlCall>().ToDictionary(call => call.Key);
        var read = observed.Select(call => Read(call, served)).ToList();
        var cases = new GraphQlCases();
        foreach (var counted in read.SelectMany(fields => fields).OrderByDescending(field => field.Places).Select(field => field.Call.Read).OfType<CountedCall>())
        {
            cases.Count(counted);
        }

        return new ReadGraphQl(cases.Observed(), [.. read.Where(fields => fields.TrueForAll(field => field.Call.Read is null)).Select(fields => fields.Min(field => field.Call.Reason)).OfType<UnreadReason>()]);
    }

    /// <summary>The operations several examples are proposed for and whose first one the mock always gives.</summary>
    internal IEnumerable<DesignNotice> Hidden(ObservedCases cases)
    {
        var byName = cases.Stream().Select(found => found.First.Operation()).ToLookup(operation => operation.InExamplesFile());
        return calls.Where(call => HidesOne(call, byName[call.Key.InExamplesFile()])).Select(FirstAlone);
    }

    /// <summary>
    /// Each field an observed call asks of the root type, but those that question the schema itself: a call of its operation, whatever the
    /// others, with the places it asks for. A server refuses the whole query when the schema does not have one of them.
    /// </summary>
    private List<(int Places, CallReading<CountedCall> Call)> Read(ObservedGraphQl observed, Dictionary<OperationKey, GraphQlCall> served)
    {
        var mutates = observed.Asked.Root == MutationRoot;
        var asked = observed.Asked.Selection.Of(observed.Asked.Root, types).Where(field => !field.Name().StartsWith(OfSchema, StringComparison.Ordinal))
            .Select(field => (Field: field, Key: OperationKey.OfGraphQl(field.Name(), mutates))).ToList();
        if (asked.Exists(field => !Declares(field.Key, field.Field, served)))
        {
            return [(0, UnreadReason.OutsideSchema)];
        }

        var answers = observed.Request.Answered.To(asked.Select(field => field.Field.Field.Alias).ToHashSet());
        return [.. asked.Select(field => served.TryGetValue(field.Key, out var call)
            ? (call.Places(field.Field, types), answers(field.Field.Field.Alias) is { } answered ? call.Read(field.Field, types, answered) : UnreadReason.NoResponseBody)
            : (0, UnreadReason.TooLarge))];
    }

    /// <summary>Whether the schema has the operation and all that is asked of it; what is asked of one no example is designed for is not judged.</summary>
    private bool Declares(OperationKey key, SelectedField asked, Dictionary<OperationKey, GraphQlCall> served) => served.TryGetValue(key, out var call)
        ? call.Allows(asked, types)
        : Operations().Contains(key);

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
        var byName = kept.Select(example => example.Operation()).ToLookup(operation => operation.InExamplesFile());
        var operations = Operations().ToHashSet();
        return new ExampleDesign(
            new ExampleSet([.. kept.Select(example => Named(example, operations))]),
            [.. designed.Gaps(), .. designed.Examples.Stream().Where(example => !within.Contains(example))
                .Select(example => Left(example, distinct.Contains(example) ? GapReason.TooManyExamples : GapReason.SameArguments)).Distinct()],
            [.. calls.Where(call => HidesOne(call, byName[call.Key.InExamplesFile()])).Select(FirstAlone)]);
    }

    private static ComparedArguments Compared(Example example) =>
        new(example.Operation().InExamplesFile(), GraphQlAnswering.Compared(JsonMembers.Of(example.Request().Body!.Json).Member("variables")));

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
    private static bool HidesOne(IGraphQlCall call, IEnumerable<OperationKey> sameName) => !call.IsChosenByArguments && sameName.Skip(1).Contains(call.Key);

    private static DesignNotice FirstAlone(IGraphQlCall call) => new(call.Key, DesignNoticeReason.MockAnswersFirstExample);

    /// <summary>The example under a name the file holds once: a mutation named as a query shares its place there.</summary>
    private static Example Named(Example example, HashSet<OperationKey> operations) =>
        example.Operation() == OperationKey.OfGraphQl(example.Operation().InExamplesFile(), mutation: true)
        && operations.Contains(OperationKey.OfGraphQl(example.Operation().InExamplesFile(), mutation: false))
            ? new Example(new ExampleKey(example.Operation(), new ExampleName(MutationPrefix + example.Name())), example.Label(), example.Exchange(), example.Values())
            : example;
}

/// <summary>What the calls of a GraphQL API gave: the classes of those read, and the reason of each one that gives no example.</summary>
public sealed record ReadGraphQl(ObservedCases Cases, IReadOnlyList<UnreadReason> Unread);
