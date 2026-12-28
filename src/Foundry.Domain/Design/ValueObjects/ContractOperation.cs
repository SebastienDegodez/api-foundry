using System.Text.RegularExpressions;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>One operation of a REST contract: its key and what it exchanges, its request and every response it declares.</summary>
public sealed partial record ContractOperation(OperationKey Operation, OperationSpecification Specification)
{
    internal const int MostStates = 100;

    private const string Read = "GET ";

    /// <summary>
    /// The <c>nominal</c> example of the operation: its request's values and its first declared success response, each
    /// value resolved in the order of PRD §9 and traced to its origin; none without a success response.
    /// </summary>
    public Example? NominalExample(ValueResolution resolution)
    {
        ExampleLabel label = ExampleLabel.Of(Technique.Nominal);
        ExampleKey key = new(Operation, ExampleName.Of(label));
        return new ExampleContext(Operation, resolution).Designed(values => Specification.NominalExchange(values) is { } exchange
            ? new Example(key, label, exchange, values.Traces())
            : null);
    }

    /// <summary>
    /// The examples of its declared error responses and their negatives, their values resolved in the order of PRD §9; none
    /// when it declares no error response (E1.2, E1.17); each error response no request of the contract reaches reported
    /// instead (#626).
    /// </summary>
    internal ExampleDesign ErrorDesign(ValueResolution resolution) =>
        Specification.ErrorDesign(new ExampleContext(Operation, resolution), PathParameters());

    /// <summary>The credential it requires; none when it is not secured or accepts an anonymous call (#626).</summary>
    internal RequiredCredential? Credential() => Specification.Request.Credential();

    /// <summary>Whether its contract declares a header of that name, in any case (#965).</summary>
    internal bool DeclaresHeader(string name) => Specification.Request.Parameters.Headers().Declares(name);

    /// <summary>What the design reports about it: no declared error response (E1.2).</summary>
    internal DesignNotice? Notice() =>
        Specification.DeclaresError()
            ? null
            : new DesignNotice(Operation, DesignNoticeReason.NoDeclaredErrorResponse);

    /// <summary>
    /// What the techniques designed for it, less any example whose request asks for a stream it does not describe,
    /// followed by the <c>StreamingNotDescribed</c> notice when it offers such a stream (E1.4).
    /// </summary>
    internal ExampleDesign WithoutUndescribedStream(ExampleDesign design)
    {
        ValueList<DesignNotice> notices = Specification.StreamNotDescribed()
            ? new[] { new DesignNotice(Operation, DesignNoticeReason.StreamingNotDescribed) }.ToValueList()
            : [];
        return design.Keeping(Admits).Plus(new ExampleDesign(new ExampleSet([]), [], notices));
    }

    /// <summary>
    /// Whether an example a technique designed for it may be kept: not when its request asks for a stream the operation
    /// does not describe (E1.4).
    /// </summary>
    private bool Admits(Example example) => !(Specification.StreamNotDescribed() && example.Request().AsksForStream());

    /// <summary>
    /// The example of a designed value of one field, labelled and named after it, the value traced to the label's
    /// technique, its other values resolved in the order of PRD §9; none when the operation declares no response for it.
    /// </summary>
    internal Example? ExampleWith(ExampleLabel label, NamedField field, DesignedValue value, ValueResolution resolution) =>
        new ExampleContext(Operation, resolution).Designed(With(label, field, value));

    /// <summary>The same example, when no earlier example of the operation sends the same request: that one would stand for the value already.</summary>
    internal Example? RepresentativeWith(ExampleLabel label, NamedField field, DesignedValue value, ValueResolution resolution) =>
        new ExampleContext(Operation, resolution).DesignedApart(With(label, field, value));

    private Func<ExampleValues, Example?> With(ExampleLabel label, NamedField field, DesignedValue value)
    {
        ExampleKey key = new(Operation, ExampleName.Of(label, field.Name, value.CaseName));
        return values => Specification.ExchangeWith(field.Field, value, value.SetBy(label), values) is { } exchange
            ? new Example(key, label, exchange, values.Traces())
            : null;
    }

    /// <summary>
    /// One example per state of the resource it reads (E3.5, §8): for a <c>GET</c> whose first success body has a top-level
    /// enumerated state field (<see cref="StateField.Names"/>), the nominal example with that field set to each enumerated
    /// value and its identifier to the one the request names, at most <see cref="MostStates"/>, traced to the label's technique and named
    /// <c>&lt;algorithm&gt; &lt;field&gt; &lt;state&gt;</c>, a value the enumeration repeats once; none otherwise.
    /// </summary>
    internal IEnumerable<Example> StateExamples(ExampleLabel label, ValueResolution resolution) =>
        Specification.StateField() is { } field && Operation.Value.StartsWith(Read, StringComparison.Ordinal)
            ? Distinct(label, field).Select(state => StateExample(label, field, state, resolution)).OfType<Example>()
            : [];

    /// <summary>The states of the field, each example name once, in contract order.</summary>
    // Stryker disable once Linq : a GroupBy group is never empty
    private static IEnumerable<ExampleValue> Distinct(ExampleLabel label, RequestField field) =>
        field.Schema.Enumeration.First(MostStates)
            .GroupBy(state => ExampleName.Of(label, field.Path.Text(), state.Text()))
            .Select(states => states.First());

    private Example? StateExample(ExampleLabel label, RequestField field, ExampleValue state, ValueResolution resolution)
    {
        ExampleKey key = new(Operation, ExampleName.Of(label, field.Path.Text(), state.Text()));
        ResolvedValue designed = new(state, ValueOrigin.SetBy(label));
        return new ExampleContext(Operation, resolution).Designed(values =>
        {
            if (Specification.NominalExchange(values) is not { } nominal)
            {
                return null;
            }

            var response = Identified(nominal.Response, values)
                .WithBodyField(field.Path, values.Designed(field.Path.InResponseBody(), designed));
            return new Example(key, label, new ExampleExchange(nominal.Request, response), values.Traces());
        });
    }

    /// <summary>
    /// The response of a state on the resource its request names: each identifier its body gives takes the value of the path
    /// parameter it answers, even when the contract declares an example of the body, whose other values are kept. An
    /// identifier the body leaves out, or whose schema refuses that value, stays as it is.
    /// </summary>
    private ExampleResponse Identified(ExampleResponse response, ExampleValues values)
    {
        var members = response.Payload?.Body is { } body ? JsonText.Members(body) : null;
        return Specification.AnsweredIdentifiers(Operation, PathParameters())
            .Where(answered => members?.ContainsKey(answered.Field.Path.Last()) == true)
            .Aggregate(response, (identified, answered) =>
                values.Asked(answered.Parameter) is { } asked && new DrawnIdentifier(answered.Parameter, asked).Written(answered.Field.Schema) is { } written
                    ? identified.WithBodyField(answered.Field.Path, values.GivenAgain(answered.Field.Path.InResponseBody(), written))
                    : identified);
    }

    internal CoverageGap Gap(ExampleLabel label, RequestField field, GapReason reason) =>
        new(Operation, field.Path.Text(), label, reason);

    internal bool DeclaresValidationError() => Specification.DeclaresValidationError();

    internal ValueList<RequestField> Fields() => Specification.Fields();

    /// <summary>Its fields, each under the name the examples this algorithm designs for it carry.</summary>
    internal IEnumerable<NamedField> NamedFields(IDesignAlgorithm algorithm) =>
        NamedField.Of(
            Fields(),
            PathParameters(),
            field => algorithm.Values(field.Schema).Where(Specification.Answers).Select(value => value.CaseName));

    /// <summary>The scalar fields a call of this operation answered <c>status</c> is read on (E2.16).</summary>
    internal ObservedFields ObservedFields(string status) => Specification.ObservedFields(status);

    /// <summary>The parameters its path template names: <c>name</c> in <c>/pastry/{name}</c>.</summary>
    internal HashSet<string> PathParameters() =>
        PathParameter().Matches(Operation.Value).Select(match => match.Groups[1].Value).ToHashSet();

    /// <summary>
    /// The example a scenario produces (E1.3), named <c>name</c>: the nominal exchange with the scenario's values added at
    /// rank 2 of the resolution (PRD §9), each value the request schema rejects noted <c>OutsideContract</c>; none without
    /// a success response.
    /// </summary>
    internal Example? ScenarioExample(string name, ScenarioTrace scenario, OrderedDictionary<string, string> cells, ValueResolution resolution)
    {
        ExampleKey key = new(Operation, new ExampleName(name));
        ExampleContext context = new(Operation, resolution.With(new GherkinValues(scenario.Reference, cells)));
        ValueList<ValueNote> rejected = Specification.Request.Rejected(cells);
        return context.Designed(values => Specification.NominalExchange(values) is { } exchange
            ? new Example(key, ExampleLabel.Of(scenario), exchange, values.Traces().Noted(rejected))
            : null);
    }

    [GeneratedRegex("\\{([^}]+)\\}")]
    private static partial Regex PathParameter();
}
