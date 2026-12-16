namespace Foundry.Domain.Catalogue;

/// <summary>
/// A parameter of the request of an example, as Microcks imported it (FR-104, EP-001-S08): its name and its value, a
/// parameter of the path of the operation or of its query string.
/// </summary>
public sealed record RequestParameter(string Name, string Value)
{
    /// <summary>Whether the path of the operation, a template such as <c>/payments/{paymentId}/capture</c>, holds this parameter.</summary>
    public bool IsIn(string template) => template.Contains(Placeholder(), StringComparison.Ordinal);

    /// <summary>The template with this parameter written in place, its value escaped as a segment of a path.</summary>
    public string WrittenInto(string template) => template.Replace(Placeholder(), Uri.EscapeDataString(Value), StringComparison.Ordinal);

    /// <summary>This parameter as a pair of a query string, <c>name=value</c>, both escaped.</summary>
    public string AsQueryPair() => Uri.EscapeDataString(Name) + "=" + Uri.EscapeDataString(Value);

    private string Placeholder() => "{" + Name + "}";
}
