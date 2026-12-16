namespace Foundry.Domain.Design;

/// <summary>
/// The parameters of the request of an example Microcks imported, in their order (FR-104, FR-105, EP-001-S08): Microcks
/// keeps those of its path among those of its query. The path template of its operation takes those it names; the others
/// make its query string.
/// </summary>
public sealed class ExampleRequestParameters
{
    private readonly IReadOnlyList<ExampleRequestParameter> parameters;

    private ExampleRequestParameters(IReadOnlyList<ExampleRequestParameter> parameters)
    {
        this.parameters = parameters;
    }

    /// <summary>These parameters, in this order.</summary>
    public static ExampleRequestParameters Of(IEnumerable<ExampleRequestParameter> parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        return new([.. parameters]);
    }

    /// <summary>The path of <paramref name="template"/>, each parameter it names in place.</summary>
    internal string PathOn(RequestPathTemplate template) =>
        template.With(parameters.Where(template.Names));

    /// <summary>The query string beside <paramref name="template"/>: the parameters it does not name, in their order.</summary>
    internal string QueryBeside(RequestPathTemplate template) =>
        string.Join('&', parameters.Where(parameter => !template.Names(parameter)).Select(parameter => parameter.InQuery()));
}
