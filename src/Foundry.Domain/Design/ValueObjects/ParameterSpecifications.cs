using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The parameters of an operation by name, in contract order, and the values the contract's own named examples give its
/// path parameters: Microcks already serves an example on each of them (PRD §5).
/// </summary>
public sealed class ParameterSpecifications
{
    private readonly OrderedDictionary<string, SchemaSpecification> parameters;
    private readonly Dictionary<string, IReadOnlyList<ExampleValue>> served;

    public ParameterSpecifications(OrderedDictionary<string, SchemaSpecification> parameters)
        : this(parameters, new Dictionary<string, IReadOnlyList<ExampleValue>>())
    {
    }

    /// <summary>The parameters, and by name the values the contract's named examples give its path parameters.</summary>
    public ParameterSpecifications(OrderedDictionary<string, SchemaSpecification> parameters, IReadOnlyDictionary<string, IReadOnlyList<ExampleValue>> served)
    {
        this.parameters = new OrderedDictionary<string, SchemaSpecification>(parameters);
        this.served = new Dictionary<string, IReadOnlyList<ExampleValue>>(served);
    }

    public static ParameterSpecifications None() => new(new OrderedDictionary<string, SchemaSpecification>());

    /// <summary>The schema of the parameter of that name, if the operation declares it.</summary>
    internal SchemaSpecification? Schema(string name) => parameters.TryGetValue(name, out var schema) ? schema : null;

    /// <summary>The names of its parameters, in contract order.</summary>
    internal IReadOnlyList<string> Names() => [.. parameters.Keys];

    internal IEnumerable<string> FieldNames() => parameters
        .SelectMany(parameter => new[] { parameter.Key }.Concat(parameter.Value.FieldNames()));

    /// <summary>
    /// The nominal values, where each parameter named in <c>absent</c> takes a value the contract does not declare for it,
    /// for an error example of the response <c>status</c>.
    /// </summary>
    internal ExampleParameters AbsentValues(IReadOnlySet<string> absent, string status, ExampleValues values) =>
        Resolved(parameters.Select(parameter => (parameter.Key, Value: absent.Contains(parameter.Key)
            ? parameter.Value.AbsentValue(parameter.Key, status)
            : values.Parameter(parameter.Key, parameter.Value, Served(parameter.Key)))));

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
            : values.Parameter(parameter.Key, parameter.Value, Served(parameter.Key)))));

    /// <summary>The values the contract's named examples give that parameter.</summary>
    private IReadOnlyList<ExampleValue> Served(string name) => served.GetValueOrDefault(name) ?? [];

    private static ExampleParameters Resolved(IEnumerable<(string Name, ExampleValue? Value)> found) => new(
        new OrderedDictionary<string, ExampleValue>(found
            .Where(parameter => parameter.Value is not null)
            .Select(parameter => KeyValuePair.Create(parameter.Name, parameter.Value!))));
}
