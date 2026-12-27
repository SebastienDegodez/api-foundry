namespace Foundry.Domain.ContractScores.Contract;

/// <summary>A way to authenticate a contract declares: its words, and how it works.</summary>
public sealed record AccessScheme(SchemeWording Wording, AccessMechanism Mechanism) : IPlaced
{
    public ContractPlace Place => new(Wording.Name);
}

/// <summary>The words of a way to authenticate: its name in the contract, and whether the contract explains it.</summary>
public sealed record SchemeWording(string Name, bool Explained);

/// <summary>How one authenticates: where the key goes (<c>query</c>), none for a scheme without key, and the names of the OAuth flows (<c>implicit</c>).</summary>
public sealed record AccessMechanism(string? KeyPlace, IReadOnlyList<string> Flows)
{
    /// <summary>The flow a person lets an application act in their name by.</summary>
    private const string OnBehalf = "authorizationCode";

    /// <summary>The flows RFC 9700 forbids or advises against: a password given to an application, a token returned in an address.</summary>
    private static readonly string[] UnsafeFlows = ["password", "implicit"];

    /// <summary>Whether it keeps its secrets out of the addresses, which end in the logs, and asks nobody for a password.</summary>
    internal bool IsSafe() => KeyPlace != "query" && !Flows.Any(UnsafeFlows.Contains);

    /// <summary>Whether it hands tokens out by OAuth flows the contract tells.</summary>
    internal bool HasFlows() => Flows.Count > 0;

    /// <summary>Whether an application, or an agent, may act for a person who agreed to it.</summary>
    internal bool ActsForAPerson() => Flows.Contains(OnBehalf);
}

/// <summary>The ways to authenticate a contract declares.</summary>
public sealed record AccessSchemes(IReadOnlyList<AccessScheme> All)
{
    /// <summary>Those that expose no secret.</summary>
    internal Judgement Safe() => Judgement.Of(All, scheme => scheme.Mechanism.IsSafe());

    /// <summary>Whether one of them lets an agent act for a person; nothing to judge in a contract without any OAuth flow.</summary>
    internal Judgement ActForAPerson() =>
        All.Any(scheme => scheme.Mechanism.HasFlows()) ? Judgement.Once(All.Any(scheme => scheme.Mechanism.ActsForAPerson())) : Judgement.Nothing;

    /// <summary>Those the contract explains.</summary>
    internal Judgement Explained() => Judgement.Of(All, scheme => scheme.Wording.Explained);
}
