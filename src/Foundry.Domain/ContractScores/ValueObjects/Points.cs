namespace Foundry.Domain.ContractScores;

/// <summary>The points earned out of those a contract could earn: <c>11 / 15</c>.</summary>
public sealed record Points(int Earned, int Possible)
{
    /// <summary>No point to earn: where a total starts.</summary>
    public static Points None { get; } = new(0, 0);

    /// <summary>The share earned, out of 100, rounded down; none earned where there is nothing to earn.</summary>
    public int Percent() => Possible == 0 ? 0 : Earned * 100 / Possible;

    /// <summary>Whether they are a smaller share than the others, exactly, below a percent too.</summary>
    internal bool AreUnder(Points other) => (long)Earned * other.Possible < (long)other.Earned * Possible;

    /// <summary>The points to add to reach this share, out of 100, of the same possible; none once reached.</summary>
    internal int MissingFor(int percent) => Math.Max((((percent * Possible) + 99) / 100) - Earned, 0);

    /// <summary>These points with the others.</summary>
    internal Points Plus(Points other) => new(Earned + other.Earned, Possible + other.Possible);
}
