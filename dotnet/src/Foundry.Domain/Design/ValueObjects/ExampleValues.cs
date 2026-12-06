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

    internal ExampleValue? Parameter(string name, SchemaSpecification schema) =>
        composer.Resolve(new ValueField(operation, ValuePath.Parameter(name), name, schema, null));

    /// <summary>
    /// The value a technique sets on the field it varies, traced to that technique in place of the value resolved there
    /// (E1.2, E1.8).
    /// </summary>
    internal ExampleValue Designed(ValuePath path, ResolvedValue designed) => composer.Designed(path, designed);

    /// <summary>
    /// The value a technique sets on the parameter it varies, traced to that technique; a path parameter's value is
    /// taken from the other examples of the operation (PRD §5).
    /// </summary>
    internal ExampleValue DesignedParameter(string name, SchemaSpecification schema, ResolvedValue designed) =>
        composer.Designed(new ValueField(operation, ValuePath.Parameter(name), name, schema, null), designed);

    internal ExampleValue? RequestBody(SchemaSpecification schema) =>
        composer.Resolve(new ValueField(operation, ValuePath.RequestBody(), Body, schema, null));

    /// <summary>
    /// The response body: its schema's value, the first declared example enclosing it; the declared example alone, from
    /// the contract, without schema.
    /// </summary>
    internal ExampleValue? ResponseBody(SchemaSpecification? schema, ExampleValue? declared) =>
        schema is not null
            ? composer.Resolve(new ValueField(operation, ValuePath.ResponseBody(), Body, schema, declared))
            : composer.Declared(ValuePath.ResponseBody(), declared);

    internal ValueTraces Traces() => composer.Traces();
}
