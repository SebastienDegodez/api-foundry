namespace Foundry.Domain.Catalogue;

/// <summary>How many times a message gives a field, and of what: the type of the keys of a map, or the name of the exclusive choice; none for another one.</summary>
public sealed record GrpcOccurrence(GrpcLabel Label, string? Of)
{
    /// <summary>The name of the exclusive choice the field is part of; none for another one.</summary>
    public string? Choice() => Label == GrpcLabel.OneOf ? Of : null;
}
