namespace Foundry.Domain.Catalogue;

/// <summary>A field of a message.</summary>
public sealed record GrpcField(GrpcNaming Naming, GrpcSlot Slot)
{
    /// <summary>What a page writes around a field: the names of what it says of it, and their punctuation.</summary>
    private const int Wrapping = 150;

    public string Type() => Slot.Shape.Type;

    public GrpcOccurrence Occurrence() => Slot.Shape.Occurrence;

    /// <summary>The characters a page writes of it.</summary>
    internal long Weight() => Naming.Weight() + Type().Length + (Occurrence().Of?.Length ?? 0) + Wrapping;
}
