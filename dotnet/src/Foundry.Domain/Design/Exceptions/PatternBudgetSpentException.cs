namespace Foundry.Domain.Design;

/// <summary>A step pattern read more of a step than its budget allows.</summary>
internal sealed class PatternBudgetSpentException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "PatternBudgetSpent";
}
