namespace Foundry.Domain.Design;

/// <summary>One resolved value of an example and where it came from (E1.8): its path in the example, and the value with its origin.</summary>
public sealed record ValueTrace(ValuePath Path, ResolvedValue Resolved)
{
    public ValueTrace(ValuePath path, ExampleValue value, ValueOrigin origin)
        : this(path, new ResolvedValue(value, origin))
    {
    }

    public ExampleValue Value() => Resolved.Value;

    public ValueOrigin Origin() => Resolved.Origin;
}
