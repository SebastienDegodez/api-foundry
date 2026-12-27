namespace Foundry.Domain.ContractScores;

/// <summary>A way to authenticate a contract declares: how it works, and whether the contract explains it.</summary>
public sealed record AccessScheme(AccessMechanism Mechanism, bool Explained);

/// <summary>How one authenticates: where the key goes (<c>query</c>), none for a scheme without key, and the names of the OAuth flows (<c>implicit</c>).</summary>
public sealed record AccessMechanism(string? KeyPlace, IReadOnlyList<string> Flows)
{
    /// <summary>The flow a person lets an application act in their name by.</summary>
    private const string OnBehalf = "authorizationCode";

    /// <summary>The flows RFC 9700 forbids or advises against: a password given to an application, a token returned in an address.</summary>
    private static readonly string[] UnsafeFlows = ["password", "implicit"];

    /// <summary>Whether it keeps its secrets out of the addresses, which end in the logs, and asks nobody for a password.</summary>
    internal bool IsSafe() => KeyPlace != "query" && !Flows.Any(UnsafeFlows.Contains);

    /// <summary>Whether an application, or an agent, may act for a person who agreed to it.</summary>
    internal bool ActsForAPerson() => Flows.Contains(OnBehalf);
}

/// <summary>The ways to authenticate a contract declares.</summary>
public sealed record AccessSchemes(IReadOnlyList<AccessScheme> All)
{
    /// <summary>Those that expose no secret.</summary>
    internal Share Safe() => Share.Of(All, scheme => scheme.Mechanism.IsSafe());

    /// <summary>Whether one of them lets an agent act for a person.</summary>
    internal Share ActForAPerson() => Share.Once(All.Any(scheme => scheme.Mechanism.ActsForAPerson()));

    /// <summary>Those the contract explains.</summary>
    internal Share Explained() => Share.Of(All, scheme => scheme.Explained);
}
