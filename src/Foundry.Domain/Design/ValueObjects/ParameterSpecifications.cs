using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The parameters of an operation by name, in contract order, and the values the contract's own named examples give its
/// path parameters: Microcks already serves an example on each of them (PRD §5).
/// </summary>
public sealed class ParameterSpecifications
{
    private readonly OrderedDictionary<string, SchemaSpecification> parameters;
    private readonly ParameterDeclarations declarations;

    public ParameterSpecifications(OrderedDictionary<string, SchemaSpecification> parameters)
        : this(parameters, new Dictionary<string, IReadOnlyList<ExampleValue>>())
    {
    }

    /// <summary>The parameters, and by name the values the contract's named examples give its path parameters.</summary>
    public ParameterSpecifications(OrderedDictionary<string, SchemaSpecification> parameters, IReadOnlyDictionary<string, IReadOnlyList<ExampleValue>> served)
        : this(parameters, served, RequestRequirements.None())
    {
    }

    /// <summary>
    /// The parameters, by name the values the contract's named examples give its path parameters, and what a request must
    /// send (#626).
    /// </summary>
    public ParameterSpecifications(
        OrderedDictionary<string, SchemaSpecification> parameters, IReadOnlyDictionary<string, IReadOnlyList<ExampleValue>> served, RequestRequirements requirements)
    {
        this.parameters = new OrderedDictionary<string, SchemaSpecification>(parameters);
        declarations = new ParameterDeclarations(served, requirements);
    }

    /// <summary>The credential a request must send; none when the operation is not secured (#626).</summary>
    internal RequiredCredential? Credential() => declarations.Requirements.Credential;

    /// <summary>The headers a request declares, its credential left out (#965).</summary>
    internal HeaderSpecifications Headers() => declarations.Requirements.Headers;

    /// <summary>
    /// The parameters a request must send and may leave out without naming another path: the required ones its path does not
    /// name, in contract order (#626).
    /// </summary>
    internal IEnumerable<string> Omissible(IReadOnlySet<string> pathParameters) =>
        parameters.Keys.Where(name => declarations.Requirements.Parameters.Contains(name) && !pathParameters.Contains(name));

    public static ParameterSpecifications None() => new(new OrderedDictionary<string, SchemaSpecification>());

    /// <summary>The schema of the parameter of that name, if the operation declares it.</summary>
    internal SchemaSpecification? Schema(string name) => parameters.TryGetValue(name, out var schema) ? schema : null;

    /// <summary>The names of its parameters, in contract order.</summary>
    internal IReadOnlyList<string> Names() => [.. parameters.Keys];

    internal IEnumerable<string> FieldNames() => parameters
        .SelectMany(parameter => new[] { parameter.Key }.Concat(parameter.Value.FieldNames()))
        .Concat(Headers().FieldNames());

    /// <summary>
    /// The nominal values, where each parameter named in <c>absent</c> takes a value the contract does not declare for it,
    /// for an error example of the response <c>status</c>.
    /// </summary>
    internal ExampleParameters AbsentValues(IReadOnlySet<string> absent, string status, ExampleValues values) =>
        Resolved(parameters.Select(parameter => (parameter.Key, Value: absent.Contains(parameter.Key)
            ? parameter.Value.AbsentValue(parameter.Key, status)
            : values.Parameter(parameter.Key, parameter.Value, Served(parameter.Key)))), values);

    /// <summary>The parameters whose schema resolves to a value, with that value.</summary>
    internal ExampleParameters NominalValues(ExampleValues values) => ValuesWith(FieldPath.Root(), null, values);

    /// <summary>
    /// The nominal values, the parameter of that name set to the designed value, which is not resolved but traced to its
    /// technique.
    /// </summary>
    internal ExampleParameters NominalValuesWith(FieldPath name, ResolvedValue designed, ExampleValues values) =>
        ValuesWith(name, designed, values);

    /// <summary>The scalar parameters, as request fields.</summary>
    internal ValueList<RequestField> Fields() => parameters.Where(parameter => parameter.Value.IsScalar())
        .Select(parameter => new RequestField(FieldLocation.Parameter, FieldPath.Of(parameter.Key), parameter.Value))
        .ToValueList();

    private ExampleParameters ValuesWith(FieldPath name, ResolvedValue? designed, ExampleValues values) =>
        Resolved(parameters.Select(parameter => (parameter.Key, Value: designed is not null && name.Text() == parameter.Key
            ? values.DesignedParameter(parameter.Key, parameter.Value, designed)
            : values.Parameter(parameter.Key, parameter.Value, Served(parameter.Key)))), values);

    private IReadOnlyList<ExampleValue> Served(string name) => declarations.Served(name);

    /// <summary>The parameters that have a value, with the headers the request sends.</summary>
    private ExampleParameters Resolved(IEnumerable<(string Name, ExampleValue? Value)> found, ExampleValues values) => new(
        new OrderedDictionary<string, ExampleValue>(found
            .Where(parameter => parameter.Value is not null)
            .Select(parameter => KeyValuePair.Create(parameter.Name, parameter.Value!))),
        Headers().NominalValues(values));
}
