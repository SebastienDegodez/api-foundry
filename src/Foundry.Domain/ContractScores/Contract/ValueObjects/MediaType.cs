namespace Foundry.Domain.ContractScores.Contract;

/// <summary>The media type of a content, as the contract writes it (<c>application/json; charset=utf-8</c>).</summary>
public sealed record MediaType(string Written)
{
    /// <summary>Whether its text is JSON, so that a schema judges it: <c>application/json</c>, a type ending in <c>+json</c>, or any type at all (<c>*/*</c>), as the generators write it.</summary>
    public bool IsJson() => Name() is "*/*" or "application/*" || Ends("/json") || Ends("+json");

    /// <summary>Whether it is the standard format of an error (RFC 9457).</summary>
    internal bool IsProblem() => string.Equals(Name(), "application/problem+json", StringComparison.OrdinalIgnoreCase);

    private bool Ends(string suffix) => Name().EndsWith(suffix, StringComparison.OrdinalIgnoreCase);

    private string Name() => Written.Split(';')[0].Trim();
}
