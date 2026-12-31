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
        var joined = cases.FindIndex(found => found.Opened.Agrees(call.Asked));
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

/// <summary>One case: the call that opened it, which every other agrees with, and what its calls gave.</summary>
internal sealed record GraphQlCase(AskedReading Opened, GraphQlTally Tally)
{
    internal static GraphQlCase Of(CountedCall call, bool free) =>
        new(call.Asked, new GraphQlTally(CaseTally.First(call.Asked.Reading.Readings), free ? call.Told : null));

    /// <summary>Whether its example has these arguments.</summary>
    internal bool Answers(ComparedArguments arguments) => Tally.Kept?.Arguments == arguments;

    /// <summary>Once one more call is of it, which gives its example when it has none and those arguments are free.</summary>
    internal GraphQlCase Counted(CountedCall call, bool free)
    {
        var counted = Tally.Values.Counted(call.Asked.Reading.Readings);
        return this with
        {
            Tally = free && Tally.Kept is null
                ? new GraphQlTally(counted.From(call.Asked.Reading.Readings), call.Told)
                : Tally with { Values = counted },
        };
    }

    internal void TellTo(ObservedCases observed)
    {
        if (Tally.Kept is null)
        {
            observed.LeaveOut(Tally.Values.Calls);
            return;
        }

        observed.Add(Opened.Reading.Key, Tally.Kept.Example, Tally.Values);
    }
}

/// <summary>What the calls of a case gave their fields, and the one its example is, when one is free.</summary>
internal sealed record GraphQlTally(CaseTally Values, ToldCall? Kept);

/// <summary>A call read as one of its operation, and the example it gives.</summary>
internal sealed record CountedCall(AskedReading Asked, ToldCall Told);

/// <summary>The example a call gives under its name, and what the mock finds it by.</summary>
internal sealed record ToldCall(ComparedArguments Arguments, Func<ExampleName, FirstCall> Example);

/// <summary>What tells an example apart for the mock: the name of the operation, which a query and a mutation share, and its arguments.</summary>
internal sealed record ComparedArguments(string Operation, string Arguments);

/// <summary>What a call gave each field of its operation, and those it asked.</summary>
internal sealed record AskedReading(CaseReading Reading, AskedPlaces Asked)
{
    /// <summary>Whether two calls of an operation are of the same class on every field both asked.</summary>
    internal bool Agrees(AskedReading other) => Reading.Key.Operation == other.Reading.Key.Operation
        && Reading.Readings.DifferingFrom(other.Reading.Readings).All(field => !Asks(field) || !other.Asks(field));

    private bool Asks(ObservedField field) => !field.IsInResponse() || Asked.Holds(field.Field.Path);
}
