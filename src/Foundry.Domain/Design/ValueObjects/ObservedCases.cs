namespace Foundry.Domain.Design;

/// <summary>
/// The classes of the observed calls of one contract, in the order they first appear (E2.16): at most
/// <see cref="ObservedCalls.CandidateLimit"/>, each with its candidate numbered <c>traffic-N</c> per operation (a query
/// and a mutation of the same name share theirs, as they share their place in the file) and the calls
/// it stands for.
/// </summary>
public sealed class ObservedCases
{
    private readonly OrderedDictionary<CaseKey, ObservedCase> cases;
    private readonly LeftOutCalls leftOut;

    internal ObservedCases()
        : this(new LeftOutCalls())
    {
    }

    /// <summary>No class yet, those calls being left out already.</summary>
    internal ObservedCases(LeftOutCalls leftOut)
        : this(new OrderedDictionary<CaseKey, ObservedCase>(), leftOut)
    {
    }

    private ObservedCases(OrderedDictionary<CaseKey, ObservedCase> cases, LeftOutCalls leftOut)
    {
        this.cases = cases;
        this.leftOut = leftOut;
    }

    /// <summary>
    /// Counts a call of its class; a new class takes the candidate the call gives under its name, numbered
    /// <c>traffic-N</c> after the classes its operation already has, unless the contract already has the most classes it
    /// keeps: the call is then counted as left out. The class follows the values the call gave its fields (E2.14).
    /// </summary>
    internal void Count(CaseReading reading, Func<ExampleName, FirstCall> candidate)
    {
        var key = reading.Key;
        if (cases.TryGetValue(key, out var found))
        {
            cases[key] = found.Counted(reading.Readings);
            return;
        }
        if (cases.Count >= ObservedCalls.CandidateLimit)
        {
            leftOut.Add();
            return;
        }
        Add(key, candidate, CaseTally.First(reading.Readings));
    }

    /// <summary>A new class whose calls are counted.</summary>
    internal void Add(CaseKey key, Func<ExampleName, FirstCall> candidate, CaseTally tally) => cases.Add(key, new ObservedCase(candidate(NextName(key)), tally));

    /// <summary>Counts the calls of a class that gives no example, every one having the arguments of another.</summary>
    internal void LeaveOut(CallCount calls) => leftOut.AddOfSameArguments(calls);

    /// <summary>
    /// The calls left out because their class came after the most classes a contract keeps (E2.16): the review says so,
    /// the cut is never silent.
    /// </summary>
    public long LeftOutCalls() => leftOut.Count;

    /// <summary>The calls of the cases that give no example, every one of them having the arguments of another one (E2.3).</summary>
    public long CallsOfSameArguments() => leftOut.OfSameArguments;

    private ExampleName NextName(CaseKey key)
    {
        var number = cases.Keys.LongCount(kept => kept.Operation.InExamplesFile() == key.Operation.InExamplesFile()) + 1;
        return new ExampleName(Technique.Traffic.Text + "-" + number.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    /// <summary>
    /// The same classes whose masked body values take the value the resolution of PRD §9 gives them, or are noted
    /// <c>MaskedValueToComplete</c> when none does or there is none, the team space having no seed (E2.15).
    /// </summary>
    public ObservedCases Unmasked(ValueResolution? chain)
    {
        if (!HoldsMaskedValue())
        {
            return this;
        }
        var unmasked = new OrderedDictionary<CaseKey, ObservedCase>();
        foreach (var (key, found) in cases)
        {
            unmasked.Add(key, found.Unmasked(chain));
        }
        return new ObservedCases(unmasked, leftOut);
    }

    /// <summary>Whether a body value of one of its classes arrived masked (E2.15).</summary>
    public bool HoldsMaskedValue() => Stream().Any(found => found.HoldsMaskedValue());

    /// <summary>One candidate per class, first appeared first.</summary>
    public ExampleSet Candidates() => new([.. Stream().Select(found => found.Candidate())]);

    public IEnumerable<ObservedCase> Stream() => cases.Values;
}
