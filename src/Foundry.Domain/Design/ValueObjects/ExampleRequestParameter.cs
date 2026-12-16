namespace Foundry.Domain.Design;

/// <summary>
/// A parameter of the request of an example Microcks imported (FR-104, FR-105, EP-001-S08): its name and its value, as
/// Microcks lists it, whether the path template of its operation names it or not.
/// </summary>
public sealed record ExampleRequestParameter(string Name, string Value)
{
    /// <summary>The parameter as a query string writes it: its name and its value, each escaped.</summary>
    internal string InQuery() => Uri.EscapeDataString(Name) + "=" + Uri.EscapeDataString(Value);
}
