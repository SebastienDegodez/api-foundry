namespace Foundry.Application.Design;

/// <summary>
/// Refusal of a divergence decision once the team space keeps as many as it may (E2.10): its journal stays bounded. Names
/// the limit.
/// </summary>
public sealed class DivergenceDecisionsFullException(int limit) : Exception(Reason)
{
    public const string Reason = "DivergenceDecisionsFull";

    public int Limit { get; } = limit;
}
