namespace Foundry.Application.Catalogue;

/// <summary>Refusal: the date until which a version stays served is before the day it is announced (FR-305, Q2).</summary>
public sealed class ServiceEndInThePastException(DateOnly until, DateOnly today) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ServiceEndInThePast";

    public DateOnly Until { get; } = until;

    public DateOnly Today { get; } = today;
}
