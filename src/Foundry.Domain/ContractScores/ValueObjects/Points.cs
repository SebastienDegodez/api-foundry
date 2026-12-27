namespace Foundry.Domain.ContractScores;

/// <summary>The points earned out of those a contract could earn: <c>11 / 15</c>.</summary>
public sealed record Points(int Earned, int Possible)
{
    /// <summary>No point to earn: where a total starts.</summary>
    public static Points None { get; } = new(0, 0);

    /// <summary>These points with the others.</summary>
    internal Points Plus(Points other) => new(Earned + other.Earned, Possible + other.Possible);
}
