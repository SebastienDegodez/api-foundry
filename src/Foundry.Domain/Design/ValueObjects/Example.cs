using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// One example of an operation: its key, the technique and algorithm that produced it (E1.2, E1.12), the request and
/// response it exchanges, and its values with their origins (E1.8); for an example a scenario produced, the label also
/// cites that scenario (E1.3).
/// <para>
/// Its heading names and labels it; its traced exchange holds the request, the response and where their values came from.
/// </para>
/// </summary>
public sealed record Example(ExampleHeading Heading, TracedExchange Traced)
{
    /// <summary>An example whose values are not traced.</summary>
    public Example(ExampleKey key, ExampleLabel label, ExampleExchange exchange)
        : this(key, label, exchange, ValueTraces.None())
    {
    }

    public Example(ExampleKey key, ExampleLabel label, ExampleExchange exchange, ValueTraces values)
        : this(new ExampleHeading(key, label), new TracedExchange(exchange, values))
    {
    }

    public ExampleKey Key() => Heading.Key;

    public ExampleLabel Label() => Heading.Label;

    public ExampleExchange Exchange() => Traced.Exchange;

    /// <summary>Its values with their origins and the notes on them (E1.8).</summary>
    public ValueTraces Values() => Traced.Values;

    public OperationKey Operation() => Heading.Operation();

    public Technique Technique() => Heading.Technique();

    public AlgorithmReference? Algorithm() => Heading.Algorithm();

    /// <summary>The scenario the example comes from, if a scenario produced it (E1.3).</summary>
    public ScenarioTrace? Scenario() => Heading.Scenario();

    /// <summary>The example's name within its operation.</summary>
    public string Name() => Heading.Name();

    public ExampleRequest Request() => Traced.Request();

    public ExampleResponse Response() => Traced.Response();

    /// <summary>
    /// The same example exchanging <c>rewritten</c>, the value at the trace's path traced in place of what was traced and
    /// noted there (E2.14, E2.15).
    /// </summary>
    internal Example Rewritten(ExampleExchange rewritten, ValueTrace trace) =>
        new(Heading, new TracedExchange(rewritten, Values().Traced(trace)));

    /// <summary>
    /// The same example with the value it holds at that path traced to that origin, unless it traces a value there
    /// already (E2.3).
    /// </summary>
    internal Example TracedAs(ValuePath path, ExampleValue value, ValueOrigin origin) =>
        Values().Traces(path)
            ? this
            : new Example(Heading, new TracedExchange(Exchange(), Values().Plus(new ValueTrace(path, value, origin))));

    /// <summary>The same example with that note on one of its values (E2.15).</summary>
    internal Example Noted(ValueNote note) =>
        new(Heading, new TracedExchange(Exchange(), Values().Noted(new[] { note })));

    /// <summary>Whether it is a negative that leaves one of these headers out (#965).</summary>
    internal bool Omits(IReadOnlySet<string> headers) =>
        Technique().Text == Design.Technique.ConstraintNegative.Text && headers.Any(header => Request().Parameters.Header(header) is null);

    /// <summary>The same example whose request does not send these headers (#965).</summary>
    internal Example Without(IReadOnlySet<string> headers) =>
        new(Heading, new TracedExchange(
            Exchange() with { Request = Request() with { Parameters = headers.Aggregate(Request().Parameters, (sent, header) => sent.WithoutHeader(header)) } }, Values()));

    /// <summary>Whether one of its values comes from the AI: the example then goes to the AI examples file (E4.4).</summary>
    public bool IsSuggestedByAi() => Values().HoldsAiValue();

    /// <summary>Whether the contract accepts every value of the example (E1.3).</summary>
    public bool IsValid() => Traced.IsValid();
}
