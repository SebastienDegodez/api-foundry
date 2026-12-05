namespace Foundry.Domain.Traffic;

/// <summary>A number of spans: those of one export, or those a queue holds (E2.1, §11 Scalabilité).</summary>
public sealed record SpanCount(int Value)
{
    public static SpanCount None() => new(0);

    public SpanCount Plus(SpanCount more) => new(Value + more.Value);

    public SpanCount Minus(SpanCount fewer) => new(Value - fewer.Value);

    /// <summary>Half of these spans, rounded down.</summary>
    public SpanCount Half() => new(Value / 2);

    public bool IsNone => Value == 0;

    /// <summary>Whether these spans stay within the bound.</summary>
    public bool Within(SpanCount bound) => Value <= bound.Value;
}
