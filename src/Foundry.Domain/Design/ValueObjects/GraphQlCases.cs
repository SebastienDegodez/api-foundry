using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The cases of the calls of a GraphQL API (E2.16), read from the one that asked for the most fields: a field one of two calls did not ask tells
/// nothing of them, so a call joins the first case it agrees with on what both asked. A case gives no example while every call of it has the
/// arguments of another example, as the mock would never give the second.
/// </summary>
internal sealed class GraphQlCases
{
    private readonly List<GraphQlCase> cases = [];
    private readonly LeftOutCalls leftOut = new();

    internal void Count(CountedCall call)
    {
        var free = cases.TrueForAll(found => !found.Answers(call.Told.Arguments));
        var joined = cases.FindIndex(found => found.Known.Takes(call.Asked));
        if (joined >= 0)
        {
            cases[joined] = cases[joined].Counted(call, free);
            return;
        }

        if (cases.Count >= ObservedCalls.CandidateLimit)
        {
            leftOut.Add();
            return;
        }

        cases.Add(GraphQlCase.Of(call, free));
    }

    /// <summary>The cases that give an example, in the order they were opened; the calls of the others are counted.</summary>
    internal ObservedCases Observed()
    {
        var observed = new ObservedCases(leftOut);
        foreach (var found in cases)
        {
            found.TellTo(observed);
        }

        return observed;
    }
}

/// <summary>One case: what is known of it, which each of its calls agrees with, and what they gave.</summary>
internal sealed record GraphQlCase(KnownCase Known, GraphQlTally Tally)
{
    internal static GraphQlCase Of(CountedCall call, bool free) =>
        new(new KnownCase(call.Asked.Reading.Key, call.Asked.Told), new GraphQlTally(CaseTally.First(call.Asked.Reading.Readings), free ? call.Told : null));

    /// <summary>Whether its example has these arguments.</summary>
    internal bool Answers(ComparedArguments arguments) => Tally.Kept?.Arguments == arguments;

    /// <summary>Once one more call is of it, which gives its example when it has none and those arguments are free.</summary>
    internal GraphQlCase Counted(CountedCall call, bool free)
    {
        var counted = Tally.Values.Counted(call.Asked.Reading.Readings);
        return new GraphQlCase(
            Known with { Told = Known.Told.With(call.Asked.Told) },
            free && Tally.Kept is null
                ? new GraphQlTally(counted.From(call.Asked.Reading.Readings), call.Told)
                : Tally with { Values = counted });
    }

    internal void TellTo(ObservedCases observed)
    {
        if (Tally.Kept is null)
        {
            observed.LeaveOut(Tally.Values.Calls);
            return;
        }

        observed.Add(Known.Class(), Tally.Kept.Example, Tally.Values);
    }
}

/// <summary>What is known of a case: its operation and the shape of its answer, as its first call told them, and the partition of each field asked.</summary>
internal sealed record KnownCase(CaseKey Opened, AskedPartitions Told)
{
    internal bool Takes(AskedReading call) => Opened.Operation == call.Reading.Key.Operation && Told.Agrees(call.Told);

    /// <summary>Its class: two cases differ on a field both know, or on one the schema refuses.</summary>
    internal CaseKey Class() => Opened with { Signature = Opened.Signature with { Partitions = Told.AsClass() } };
}

/// <summary>What the calls of a case gave their fields, and the one its example is, when one is free.</summary>
internal sealed record GraphQlTally(CaseTally Values, ToldCall? Kept);

/// <summary>A call read as one of its operation, and the example it gives.</summary>
internal sealed record CountedCall(AskedReading Asked, ToldCall Told);

/// <summary>The example a call gives under its name, and what the mock finds it by.</summary>
internal sealed record ToldCall(ComparedArguments Arguments, Func<ExampleName, FirstCall> Example);

/// <summary>What tells an example apart for the mock: the name of the operation, which a query and a mutation share, and its arguments.</summary>
internal sealed record ComparedArguments(string Operation, string Arguments)
{
    internal static ComparedArguments Of(OperationKey operation, ExampleValue arguments) => new(operation.InExamplesFile(), GraphQlAnswering.Compared(arguments.Json));
}

/// <summary>What a call gave the fields of its operation, and what that tells of its case.</summary>
internal sealed record AskedReading(CaseReading Reading, AskedPartitions Told);

/// <summary>
/// What is known of a case, one per field of the operation, in its order: the partition of a field its calls asked, none for one they did not.
/// What a call asks and those before it did not is learnt from it, so that a later call is compared with every call of the case at once.
/// </summary>
internal sealed record AskedPartitions(IReadOnlyList<AskedPartition?> Fields)
{
    /// <summary>
    /// Whether a call is of the case: the same partition wherever both tell one. A value the schema does not allow is one of its own, never taken
    /// for what the other did not ask (E2.16).
    /// </summary>
    internal bool Agrees(AskedPartitions other) => Fields.Zip(other.Fields).All(pair => pair.First == pair.Second
        || pair.First is null && !pair.Second!.IsOffContract || pair.Second is null && !pair.First!.IsOffContract);

    internal AskedPartitions With(AskedPartitions other) => new([.. Fields.Zip(other.Fields, (known, told) => known ?? told)]);

    /// <summary>The same for an answer with these errors, the last partition telling them: its codes alone make its case, whatever was asked or given beside them.</summary>
    internal AskedPartitions Answered(FieldErrors? errors) => errors is null
        ? new AskedPartitions([.. Fields, new AskedPartition(FieldPartition.Absent, false)])
        : new AskedPartitions([.. Fields.Select(_ => (AskedPartition?)null), new AskedPartition(errors.Partition(), false)]);

    internal FieldPartitions AsClass() => new(Fields.Select(field => field?.Value ?? FieldPartition.Absent));
}

/// <summary>The partition of a field a call asked, and whether the schema refuses its value: not said of a field of a type among several, which the design does not describe.</summary>
internal sealed record AskedPartition(FieldPartition Value, bool IsOffContract);
