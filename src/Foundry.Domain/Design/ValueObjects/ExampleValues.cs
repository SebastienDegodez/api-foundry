using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The values of one example's parameters and bodies: each one is a field of the operation that the
/// <see cref="ValueComposer"/> resolves, its origin recorded (E1.8).
/// </summary>
internal sealed class ExampleValues
{
    private const string Body = "body";

    private readonly OperationKey operation;
    private readonly ValueComposer composer;

    internal ExampleValues(OperationKey operation, ValueResolution resolution)
    {
        this.operation = operation;
        composer = new ValueComposer(resolution, new ValueRecorder());
    }

    /// <summary>
    /// The value of a parameter; a path parameter takes none of the values the contract's named examples give it, which
    /// Microcks already serves (<paramref name="served"/>, PRD §5).
    /// </summary>
    internal ExampleValue? Parameter(string name, SchemaSpecification schema, IReadOnlyList<ExampleValue> served)
    {
        var field = new ValueField(operation, ValuePath.Parameter(name), name, schema, null);
        composer.Served(field, served);
        return composer.Resolve(field);
    }

    /// <summary>
    /// The text a request sends in a header, resolved as a query parameter is, its origin kept; none for an optional header of
    /// a required-only example, nor when no value resolves, which is noted for a <paramref name="required"/> one (#965).
    /// </summary>
    internal string? Header(string name, SchemaSpecification schema, bool required) =>
        composer.HeaderText(new ValueField(operation, ValuePath.Header(name), name, schema, null), required);

    /// <summary>
    /// The value a technique sets on the field it varies, traced to that technique in place of the value resolved there
    /// (E1.2, E1.8).
    /// </summary>
    internal ExampleValue Designed(ValuePath path, ResolvedValue designed) => composer.Designed(path, designed);

    /// <summary>The value the request gives that parameter, with its origin.</summary>
    internal ResolvedValue? Asked(string parameter) => composer.Recorded(ValuePath.Parameter(parameter));

    /// <summary>The value the request gives, given again at <paramref name="path"/> of the response, its origin kept.</summary>
    internal ExampleValue GivenAgain(ValuePath path, ResolvedValue asked) => composer.GivenAgain(path, asked);

    /// <summary>
    /// The value a technique sets on the parameter it varies, traced to that technique; a path parameter's value is
    /// taken from the other examples of the operation (PRD §5).
    /// </summary>
    internal ExampleValue DesignedParameter(string name, SchemaSpecification schema, ResolvedValue designed) =>
        composer.Designed(new ValueField(operation, ValuePath.Parameter(name), name, schema, null), designed);

    internal ExampleValue? RequestBody(SchemaSpecification schema) =>
        composer.Resolve(new ValueField(operation, ValuePath.RequestBody(), Body, schema, null));

    /// <summary>
    /// The body of a response of <paramref name="status"/>: its schema's value, the first declared example enclosing it;
    /// the declared example alone, from the contract, without schema.
    /// </summary>
    internal ExampleValue? ResponseBody(SchemaSpecification? schema, ExampleValue? declared, string status) =>
        schema is not null
            ? composer.ResolveAnswer(new ValueField(operation, ValuePath.ResponseBody(), Body, schema, declared), status)
            : composer.Declared(ValuePath.ResponseBody(), declared);

    /// <summary>
    /// The Problem Details of an error of <paramref name="status"/> answering <paramref name="request"/>; none for a
    /// status that names no error (#625).
    /// </summary>
    internal ProblemDetails? Problem(string status, ExampleRequest request) => ProblemDetails.Of(status, request.Path(operation));

    /// <summary>The Problem Details body, each member recorded as deduced and noted to review (#625).</summary>
    internal ExampleValue Deduced(ProblemDetails problem)
    {
        foreach (var member in problem.Members())
        {
            composer.Deduced(ValuePath.ResponseBody().Property(member.Key), new ResolvedValue(member.Value, ValueOrigin.ProblemDetails()));
        }

        return problem.Body();
    }

    internal ValueTraces Traces() => composer.Traces();
}
