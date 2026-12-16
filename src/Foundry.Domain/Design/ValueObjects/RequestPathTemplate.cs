namespace Foundry.Domain.Design;

/// <summary>
/// The path template of an operation as Microcks names it (<c>/payments/{paymentId}/capture</c>), which the request of
/// one of its examples resolves (FR-104, FR-105, EP-001-S08).
/// </summary>
public sealed record RequestPathTemplate(string Value)
{
    /// <summary>Whether the template names this parameter (<c>{paymentId}</c>).</summary>
    internal bool Names(ExampleRequestParameter parameter) => Value.Contains(Placeholder(parameter), StringComparison.Ordinal);

    /// <summary>The path of the template, the value of each of these parameters, escaped as a segment, in place of its placeholder.</summary>
    internal string With(IEnumerable<ExampleRequestParameter> named) => named.Aggregate(Value, Resolved);

    private static string Resolved(string path, ExampleRequestParameter parameter) =>
        path.Replace(Placeholder(parameter), Uri.EscapeDataString(parameter.Value), StringComparison.Ordinal);

    private static string Placeholder(ExampleRequestParameter parameter) => "{" + parameter.Name + "}";
}
