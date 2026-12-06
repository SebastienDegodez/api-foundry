namespace Foundry.Domain.Design;

/// <summary>
/// A value an algorithm designs for a field: the case that names its example, and the value as JSON text in its partition,
/// valid or invalid.
/// </summary>
public sealed record DesignedValue(string CaseName, PartitionedValue Partitioned)
{
    public DesignedValue(string caseName, ExampleValue value, bool valid)
        : this(caseName, new PartitionedValue(value, valid))
    {
    }

    /// <summary>A value named after itself: a string without its quotes.</summary>
    internal static DesignedValue Of(ExampleValue value, bool valid) => new(value.Text(), value, valid);

    public ExampleValue Value() => Partitioned.Value;

    /// <summary>The value as the technique of <paramref name="label"/> sets it, traced to it (E1.8).</summary>
    internal ResolvedValue SetBy(ExampleLabel label) => new(Value(), ValueOrigin.SetBy(label));

    public bool Valid() => Partitioned.Valid;
}
