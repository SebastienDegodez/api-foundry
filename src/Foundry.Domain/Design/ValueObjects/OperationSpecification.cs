using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>What an operation exchanges: its request and its declared responses.</summary>
public sealed record OperationSpecification(RequestSpecification Request, ResponseSpecifications Responses)
{
    private const string Unauthorized = "401";
    private const string Forbidden = "403";
    private const string NotFound = "404";
    private const string Identifier = "id";

    internal IEnumerable<string> FieldNames() => Request.FieldNames().Concat(Responses.FieldNames());

    internal ExampleExchange? NominalExchange(ExampleValues values) =>
        Responses.Nominal() is { } response
            ? response.Exchange(Request.NominalRequest(values), values)
            : null;

    /// <summary>
    /// One example per declared error response a request of the contract tells apart from the nominal request (#626): the
    /// validation error response gets one negative per required parameter the nominal request sends, left out, then per
    /// constraint of the body, then per required header it sends, when it has any; the 404 one <c>declared-error</c> example whose path parameters take a value
    /// absent from the contract; the 401 of a secured operation, or its 403 when it declares no 401, one
    /// <c>declared-error</c> example its replayed request sends without the credential (E1.2, E1.17). Any other error
    /// response gets none: the design reports it, with the reason.
    /// </summary>
    internal ExampleDesign ErrorDesign(ExampleContext context, IReadOnlySet<string> pathParameters)
    {
        var validation = Responses.Validation();
        List<Example> negatives = validation is null ? [] : Negatives(context, pathParameters, validation);
        return Responses.Errors()
            .Select(response => negatives.Count > 0 && response.Equals(validation)
                ? ExampleDesign.Of(negatives)
                : ErrorDesign(context, pathParameters, response))
            .Aggregate(ExampleDesign.None(), (designed, other) => designed.Plus(other));
    }

    /// <summary>Whether its request offers a stream that none of its responses describes (E1.4); never for a message, which nothing answers, nor for a query of GraphQL.</summary>
    internal bool StreamNotDescribed() => Request.OffersStream() && !Responses.DescribeStream() && !Responses.AreOneWay() && !Responses.AreOfGraphQl();

    /// <summary>Whether it declares an error response.</summary>
    internal bool DeclaresError() => Responses.Errors().Any();

    /// <summary>
    /// The nominal request with the field set to the value, as <c>designed</c> traces it, and the response the value
    /// takes: the nominal response for a valid value, the validation error response for an invalid one; none when the
    /// operation declares no such response.
    /// </summary>
    internal ExampleExchange? ExchangeWith(RequestField field, DesignedValue value, ResolvedValue designed, ExampleValues values) =>
        Response(value) is { } response
            ? response.Exchange(Request.RequestWith(field, designed, values), values)
            : null;

    /// <summary>Whether it declares the response the value takes, so that the value gives an example.</summary>
    internal bool Answers(DesignedValue value) => Response(value) is not null;

    /// <summary>
    /// The state field of its first success body: a top-level property it enumerates whose name holds a state
    /// (<see cref="StateField.Names"/>), the first in declaration order (E3.5).
    /// </summary>
    internal RequestField? StateField() =>
        Responses.Nominal() is { } nominal
            ? Responses.BodyFields(nominal.Status)
                .Where(field => field.Path.Names.Count == 1 && Design.StateField.Names(field.Path.Last()))
                .FirstOrDefault(field => field.Schema.Enumeration.Enumerates())
            : null;

    /// <summary>
    /// The scalar properties of its first success body that carry an identifier its path asks for, each with that parameter:
    /// the property named as a path parameter (<paramref name="pathParameters"/>), else, for the identifier the path ends
    /// with (<see cref="PropagatedValues.IdentifierOf"/>), the property <c>id</c>.
    /// </summary>
    internal IEnumerable<(string Parameter, RequestField Field)> AnsweredIdentifiers(OperationKey operation, IReadOnlySet<string> pathParameters)
    {
        var fields = Responses.Nominal() is { } nominal ? Responses.BodyFields(nominal.Status).Where(field => field.Path.Names.Count == 1).ToList() : [];
        var identifier = PropagatedValues.IdentifierOf(operation);
        return pathParameters
            .Select(parameter => (parameter, Named(parameter) ?? (parameter == identifier ? Named(Identifier) : null)))
            .Where(answered => answered.Item2 is not null)
            .Select(answered => (answered.parameter, answered.Item2!));

        RequestField? Named(string name) => fields.FirstOrDefault(field => field.Path.Last() == name);
    }

    internal ValueList<RequestField> Fields() => Request.Fields();

    /// <summary>Its request's scalar fields, then those of the response body it declares for <c>status</c> (E2.16).</summary>
    internal ObservedFields ObservedFields(string status) =>
        new(Observed(Request.Fields(), Responses.BodyFields(status)),
            Observed(Request.RequiredBodyFields(), Responses.RequiredBodyFields(status)));

    private static List<ObservedField> Observed(IEnumerable<RequestField> request, IEnumerable<RequestField> response) =>
        request.Select(field => new ObservedField(CallSide.Request, field))
            .Concat(response.Select(field => new ObservedField(CallSide.Response, field))).ToList();

    private ResponseSpecification? Response(DesignedValue value) => value.Valid() ? Responses.Nominal() : Responses.Validation();

    private Example? Negative(ExampleContext context, ConstraintViolation violation, ResponseSpecification response) =>
        context.Designed(values =>
        {
            ExampleExchange exchange = response.Exchange(Request.Violating(violation, values), values);
            return new Example(new ExampleKey(context.Operation, violation.ExampleName()),
                ExampleLabel.Of(Technique.ConstraintNegative), exchange, violation.KeptFrom(values.Traces()));
        });

    /// <summary>
    /// Why no request of the contract tells this error response, outside the negatives, apart from the nominal request; none
    /// when one does: an unknown identifier in a path parameter it declares for the 404, the request without its credential for the 401 of a
    /// secured operation, or its 403 when it declares no 401 (#626).
    /// </summary>
    private UnreachableReason? Unreachable(ResponseSpecification response, IReadOnlySet<string> pathParameters) =>
        response.Status switch
        {
            Unauthorized => Request.Credential() is null ? UnreachableReason.NoCredentialRequired : null,
            Forbidden => Forbidden403(),
            NotFound => Request.Declares(pathParameters) ? null : UnreachableReason.NoPathParameter,
            _ => response.Equals(Responses.Validation()) ? UnreachableReason.NoViolatedConstraint : UnreachableReason.NotTiedToRequest,
        };

    private UnreachableReason? Forbidden403()
    {
        if (Request.Credential() is null)
        {
            return UnreachableReason.NoCredentialRequired;
        }

        return Responses.Declares(Unauthorized) ? UnreachableReason.CredentialValueUndefined : null;
    }

    private ExampleDesign ErrorDesign(ExampleContext context, IReadOnlySet<string> pathParameters, ResponseSpecification response) =>
        Unreachable(response, pathParameters) is { } reason
            ? ExampleDesign.Unreached(new UnreachableError(context.Operation, new UnreachableResponse(response.Status, reason)))
            : ExampleDesign.Of([.. new[] { DeclaredError(context, pathParameters, response) }.OfType<Example>()]);

    /// <summary>
    /// The negatives of the validation response: each required parameter left out, each constraint of the body violated, then
    /// each required header left out, last so that the others keep the path values they take without it (#965).
    /// </summary>
    private List<Example> Negatives(ExampleContext context, IReadOnlySet<string> pathParameters, ResponseSpecification validation) =>
        Request.RequiredHeaders().Aggregate(
            ParameterAndBodyNegatives(context, pathParameters, validation).ToList(),
            (named, header) => [.. named, .. new[] { HeaderOmission(context, header, ConstraintViolation.OmittingHeader(header, [.. named.Select(example => example.Name())]), validation) }.OfType<Example>()]);

    private IEnumerable<Example> ParameterAndBodyNegatives(ExampleContext context, IReadOnlySet<string> pathParameters, ResponseSpecification validation) =>
        NamedOmissions(pathParameters).Select(omitted => Omission(context, omitted.Parameter, omitted.Name, validation)).OfType<Example>()
            .Concat(Request.Violations().Select(violation => Negative(context, violation, validation)).OfType<Example>());

    /// <summary>
    /// Each required parameter with the name of the negative that leaves it out: the negatives of the body keep theirs, a
    /// parameter named as one of its fields takes another.
    /// </summary>
    private List<(string Parameter, ExampleName Name)> NamedOmissions(IReadOnlySet<string> pathParameters)
    {
        var body = Request.Violations().Select(violation => violation.ExampleName().Value).ToList();
        return Request.Omissible(pathParameters).Aggregate(
            new List<(string Parameter, ExampleName Name)>(),
            (named, parameter) => [.. named, (parameter, ConstraintViolation.OmittingParameter(parameter, [.. body, .. named.Select(omitted => omitted.Name.Value)]))]);
    }

    /// <summary>
    /// The negative leaving out a required parameter; none when the nominal request does not send it either (no value
    /// resolves for it), as nothing would tell the negative apart (#626).
    /// </summary>
    private Example? Omission(ExampleContext context, string parameter, ExampleName name, ResponseSpecification response) =>
        context.Designed(values => Request.Omitting(parameter, values) is { } request
            ? new Example(new ExampleKey(context.Operation, name),
                ExampleLabel.Of(Technique.ConstraintNegative), response.Exchange(request, values), values.Traces().Without(ValuePath.Parameter(parameter)))
            : null);

    /// <summary>The negative leaving out a required header; none when the nominal request does not send it either (#965).</summary>
    private Example? HeaderOmission(ExampleContext context, string header, ExampleName name, ResponseSpecification response) =>
        context.Designed(values => Request.OmittingHeader(header, values) is { } request
            ? new Example(new ExampleKey(context.Operation, name),
                ExampleLabel.Of(Technique.ConstraintNegative), response.Exchange(request, values), values.Traces().Without(ValuePath.Header(header)))
            : null);

    private Example? DeclaredError(ExampleContext context, IReadOnlySet<string> pathParameters, ResponseSpecification response)
    {
        ExampleLabel label = ExampleLabel.Of(Technique.DeclaredError);
        return context.Designed(values =>
        {
            ExampleExchange exchange = response.Exchange(Request.AbsentRequest(pathParameters, response.Status, values), values);
            return new Example(new ExampleKey(context.Operation, ExampleName.Of(label, response.Status)), label, exchange, values.Traces());
        });
    }
}
