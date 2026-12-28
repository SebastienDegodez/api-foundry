namespace Foundry.Domain.Catalogue;

/// <summary>A parameter of the query string of a trial, as a person reads it: not escaped.</summary>
public sealed record TrialParameter(string Name, string Value)
{
    /// <summary>The parameter escaped, which neither ends the query string nor starts another parameter.</summary>
    internal string Written() => Uri.EscapeDataString(Name) + "=" + Uri.EscapeDataString(Value);

    /// <summary>The name of a parameter as a query string writes it: <c>page+size=2</c> names « page size ».</summary>
    internal static string NameOf(string written) => Uri.UnescapeDataString(written.Split('=')[0].Replace('+', ' '));
}
