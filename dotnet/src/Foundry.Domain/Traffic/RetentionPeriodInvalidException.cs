namespace Foundry.Domain.Traffic;

/// <summary>A retention of received traffic under one day or over thirty (§11 Données, H3).</summary>
public sealed class RetentionPeriodInvalidException(long days) : ArgumentException(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "RetentionPeriodInvalid";

    /// <summary>The number of days refused.</summary>
    public long Days { get; } = days;
}
