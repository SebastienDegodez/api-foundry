namespace Foundry.Domain.ContractScores;

/// <summary>A way to authenticate a contract declares: where its key goes (<c>query</c>), none for one without key, and the names of its OAuth flows (<c>implicit</c>).</summary>
public sealed record AccessScheme(string? KeyPlace, IReadOnlyList<string> Flows)
{
    /// <summary>The flows RFC 9700 forbids or advises against: a password given to an application, a token returned in an address.</summary>
    private static readonly string[] UnsafeFlows = ["password", "implicit"];

    /// <summary>Whether it keeps its secrets out of the addresses, which end in the logs, and asks nobody for a password.</summary>
    internal bool IsSafe() => KeyPlace != "query" && !Flows.Any(UnsafeFlows.Contains);
}

/// <summary>The ways to authenticate a contract declares.</summary>
public sealed record AccessSchemes(IReadOnlyList<AccessScheme> All)
{
    /// <summary>Those that expose no secret.</summary>
    internal Share Safe() => Share.Of(All, scheme => scheme.IsSafe());
}
