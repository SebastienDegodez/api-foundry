using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>What an operation exchanges: its request and its declared responses.</summary>
public sealed record OperationSpecification(RequestSpecification Request, ResponseSpecifications Responses)
{
    internal IEnumerable<string> FieldNames() => Request.FieldNames().Concat(Responses.FieldNames());

    internal ExampleExchange? NominalExchange(ExampleValues values) =>
        Responses.Nominal() is { } response
            ? new ExampleExchange(Request.NominalRequest(values), response.Nominal(values))
            : null;

    /// <summary>
    /// One example per declared error response: the validation error response gets one negative per constraint of the body
    /// when it has any, every other error response one <c>declared-error</c> example whose path parameters take a value
    /// absent from the contract (E1.2, E1.17).
    /// </summary>
    internal IEnumerable<Example> ErrorExamples(ExampleContext context, IReadOnlySet<string> pathParameters)
    {
        var violations = Request.Violations();
        var validation = violations.Count > 0 ? Responses.Validation() : null;
        return Responses.Errors().SelectMany(response => validation is not null && validation.Equals(response)
            ? violations.Select(violation => Negative(context, violation, response))
            : new[] { DeclaredError(context, pathParameters, response) });
    }

    /// <summary>Whether its request offers a stream that none of its responses describes (E1.4).</summary>
    internal bool StreamNotDescribed() => Request.OffersStream() && !Responses.DescribeStream();

    /// <summary>Whether it declares an error response.</summary>
    internal bool DeclaresError() => Responses.Errors().Any();

    /// <summary>
    /// The nominal request with the field set to the value, as <c>designed</c> traces it, and the response the value
    /// takes: the nominal response for a valid value, the validation error response for an invalid one; none when the
    /// operation declares no such response.
    /// </summary>
    internal ExampleExchange? ExchangeWith(RequestField field, DesignedValue value, ResolvedValue designed, ExampleValues values) =>
        Response(value) is { } response
            ? new ExampleExchange(Request.RequestWith(field, designed, values), response.Nominal(values))
            : null;

    /// <summary>
    /// The state field of its first success body: a top-level property it enumerates whose name holds a state
    /// (<see cref="StateField.Names"/>), the first in declaration order (E3.5).
    /// </summary>
    internal RequestField? StateField() =>
        Responses.Nominal() is { } nominal
            ? Responses.BodyFields(nominal.Status)
                .Where(field => field.Path().Names.Count == 1 && Design.StateField.Names(field.Path().Last()))
                .FirstOrDefault(field => field.Schema.Enumeration().Enumerates())
            : null;

    internal bool DeclaresValidationError() => Responses.Validation() is not null;

    internal ValueList<RequestField> Fields() => Request.Fields();

    /// <summary>Its request's scalar fields, then those of the response body it declares for <c>status</c> (E2.16).</summary>
    internal ObservedFields ObservedFields(string status) =>
        new(Observed(Request.Fields(), Responses.BodyFields(status)),
            Observed(Request.RequiredBodyFields(), Responses.RequiredBodyFields(status)));

    private static List<ObservedField> Observed(IEnumerable<RequestField> request, IEnumerable<RequestField> response) =>
        request.Select(field => new ObservedField(CallSide.Request, field))
            .Concat(response.Select(field => new ObservedField(CallSide.Response, field))).ToList();

    private ResponseSpecification? Response(DesignedValue value) => value.Valid() ? Responses.Nominal() : Responses.Validation();

    private Example Negative(ExampleContext context, ConstraintViolation violation, ResponseSpecification response)
    {
        ExampleValues values = context.Values();
        ExampleExchange exchange = new(Request.Violating(violation, values), response.Nominal(values));
        return new Example(new ExampleKey(context.Operation, violation.ExampleName()),
            ExampleLabel.Of(Technique.ConstraintNegative), exchange, violation.KeptFrom(values.Traces()));
    }

    private Example DeclaredError(ExampleContext context, IReadOnlySet<string> pathParameters, ResponseSpecification response)
    {
        ExampleLabel label = ExampleLabel.Of(Technique.DeclaredError);
        ExampleValues values = context.Values();
        ExampleExchange exchange = new(Request.AbsentRequest(pathParameters, response.Status, values), response.Nominal(values));
        return new Example(new ExampleKey(context.Operation, ExampleName.Of(label, response.Status)), label, exchange,
            values.Traces());
    }
}
