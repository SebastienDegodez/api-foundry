namespace Foundry.Domain.Languages;

/// <summary>Refusal of an approval while review items await a decision (P-I1). Carries the reason's parameter.</summary>
public sealed class ApprovalRefusedException(int pendingCount) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point writes it in each person's language.</summary>
    public const string Reason = "ApprovalRefused";

    public int PendingCount { get; } = pendingCount;
}
