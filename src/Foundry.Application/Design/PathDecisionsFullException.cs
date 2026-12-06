namespace Foundry.Application.Design;

/// <summary>Refusal of a path decision once the team space keeps as many as it may (E2.12): its journal stays bounded. Names the limit.</summary>
public sealed class PathDecisionsFullException(int limit) : Exception(Reason)
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "PathDecisionsFull";

    public int Limit { get; } = limit;
}
