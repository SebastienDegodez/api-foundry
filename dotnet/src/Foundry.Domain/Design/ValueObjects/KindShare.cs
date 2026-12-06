namespace Foundry.Domain.Design;

/// <summary>One type observed at a place and how many values had it.</summary>
public sealed record KindShare(ObservedKind Kind, int Count)
{
    internal DocumentMapping Node() => Documents.Mapping("type", new DocumentText(Kind.Type()), "count", new DocumentNumber(Count));
}
