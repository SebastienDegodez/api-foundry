namespace Foundry.Domain.TeamContext;

/// <summary>How many times a team confirmed a learned value by correcting a proposal to it (E4.2); proposed for promotion from <see cref="Required"/>.</summary>
public sealed record Confirmations(int Count)
{
    /// <summary>The number of confirmations that proposes a value for promotion (Java <c>THRESHOLD</c>).</summary>
    internal const int Required = 3;

    /// <summary>The confirmations a value needs before it is proposed for promotion.</summary>
    public static Confirmations Threshold() => new(Required);

    internal bool ReachThreshold() => Count >= Required;
}
