using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>The request of an operation: its parameters and its optional body schema.</summary>
public sealed record RequestSpecification(ParameterSpecifications Parameters, SchemaSpecification? Body)
{
    /// <summary>The member of an OpenAI-compatible request that asks for a stream.</summary>
    internal const string Stream = "stream";

    internal IEnumerable<string> FieldNames() => Parameters.FieldNames().Concat(Body?.FieldNames() ?? []);

    internal ExampleRequest NominalRequest(ExampleValues values) => new(Parameters.NominalValues(values), NominalBody(values));

    /// <summary>
    /// The nominal request whose path parameters take a value absent from the contract, for an error example of the
    /// response <c>status</c>.
    /// </summary>
    internal ExampleRequest AbsentRequest(IReadOnlySet<string> pathParameters, string status, ExampleValues values) =>
        new(Parameters.AbsentValues(pathParameters, status, values), NominalBody(values));

    /// <summary>
    /// The nominal request without that parameter, for the negative that leaves it out; none when the nominal request does
    /// not send it (#626).
    /// </summary>
    internal ExampleRequest? Omitting(string parameter, ExampleValues values) =>
        Parameters.NominalValues(values) is var nominal && nominal.Value(parameter) is not null
            ? new ExampleRequest(nominal.Without(parameter), NominalBody(values))
            : null;

    /// <summary>
    /// The nominal request without that header, for the negative that leaves it out; none when the nominal request does not
    /// send it (#965).
    /// </summary>
    internal ExampleRequest? OmittingHeader(string header, ExampleValues values) =>
        Parameters.NominalValues(values) is var nominal && nominal.Header(header) is not null
            ? new ExampleRequest(nominal.WithoutHeader(header), NominalBody(values))
            : null;

    /// <summary>The headers a request must send, in contract order (#965).</summary>
    internal IEnumerable<string> RequiredHeaders() => Parameters.Headers().Required();

    /// <summary>The required parameters a request may leave out without naming another path, in contract order (#626).</summary>
    internal IEnumerable<string> Omissible(IReadOnlySet<string> pathParameters) => Parameters.Omissible(pathParameters);

    /// <summary>The credential a request must send; none when the operation is not secured (#626).</summary>
    internal RequiredCredential? Credential() => Parameters.Credential();

    /// <summary>Whether it declares one of these parameters, so that a request can give it another value (#626).</summary>
    internal bool Declares(IReadOnlySet<string> names) => Parameters.Names().Any(names.Contains);

    /// <summary>Whether its body offers a stream: a boolean property <c>stream</c>, the OpenAI-compatible convention (E1.4).</summary>
    internal bool OffersStream() => Body is { } schema && schema.DeclaresBoolean(Stream);

    /// <summary>One violation per constraint of the body, in contract order (E1.17).</summary>
    internal ValueList<ConstraintViolation> Violations() =>
        (Body?.Violations(FieldPath.Root()) ?? []).ToValueList();

    /// <summary>The nominal request with one field of its body violating its constraint.</summary>
    internal ExampleRequest Violating(ConstraintViolation violation, ExampleValues values) =>
        new(Parameters.NominalValues(values), violation.ApplyTo(NominalBody(values)));

    /// <summary>
    /// The nominal request, that one field set to the designed value and traced to its technique; a body field the nominal
    /// body leaves out (required-only mode) is added.
    /// </summary>
    internal ExampleRequest RequestWith(RequestField field, ResolvedValue designed, ExampleValues values)
    {
        if (field.IsInBody())
        {
            ExampleParameters nominalParameters = Parameters.NominalValues(values);
            ExampleValue body = NominalBody(values) ?? ExampleValue.EmptyObject;
            return new ExampleRequest(nominalParameters,
                body.Replaced(field.Path, values.Designed(field.ValuePath(), designed)));
        }

        return new ExampleRequest(Parameters.NominalValuesWith(field.Path, designed, values), NominalBody(values));
    }

    /// <summary>Its scalar parameters, then the scalar fields of its body.</summary>
    internal ValueList<RequestField> Fields() =>
        Parameters.Fields().Concat(Body?.BodyFields(FieldPath.Root()) ?? []).ToValueList();

    /// <summary>The scalar fields of its body a request always carries (E2.16).</summary>
    internal ValueList<RequestField> RequiredBodyFields() =>
        (Body?.RequiredBodyFields(FieldPath.Root()) ?? []).ToValueList();

    /// <summary>
    /// A note <c>OutsideContract</c> for each scalar parameter, each scalar field of the body, then each scalar header, whose schema rejects the
    /// scenario value naming it, matched by normalized name as the Gherkin source gives it its value (E1.3).
    /// </summary>
    internal ValueList<ValueNote> Rejected(OrderedDictionary<string, string> cells) => Fields()
        .Where(field => field.Rejects(cells))
        .Select(field => new ValueNote(field.ValuePath(), ValueNote.OutsideContract))
        .Concat(Parameters.Headers().Rejected(cells)).ToValueList();

    private ExampleValue? NominalBody(ExampleValues values) => Body is null ? null : values.RequestBody(Body);
}
