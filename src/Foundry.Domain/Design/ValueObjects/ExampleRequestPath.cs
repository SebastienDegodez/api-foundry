namespace Foundry.Domain.Design;

/// <summary>
/// The path and the query string of the request of an example Microcks imported (FR-104, FR-105, EP-001-S08): the path
/// template of its operation (<see cref="RequestPathTemplate"/>) takes each parameter it names in place, escaped as a
/// segment; the others make the query string, in their order, each escaped (<see cref="ExampleRequestParameters"/>).
/// </summary>
public sealed record ExampleRequestPath
{
    private ExampleRequestPath(string path, string query)
    {
        Path = path;
        Query = query;
    }

    /// <summary>The path, its parameters in place (<c>/payments/pay_31Fz9c/capture</c>).</summary>
    public string Path { get; }

    /// <summary>The query string, without its <c>?</c>; empty when none.</summary>
    public string Query { get; }

    /// <summary>The path and the query string of the request whose path template is <paramref name="template"/>, with these parameters.</summary>
    public static ExampleRequestPath Of(RequestPathTemplate template, ExampleRequestParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(template);
        ArgumentNullException.ThrowIfNull(parameters);
        return new(parameters.PathOn(template), parameters.QueryBeside(template));
    }
}
