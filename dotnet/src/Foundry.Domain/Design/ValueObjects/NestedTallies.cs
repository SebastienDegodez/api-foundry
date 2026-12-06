namespace Foundry.Domain.Design;

/// <summary>
/// What the objects and arrays observed at one place held: their members (<see cref="MemberTallies"/>) and their
/// elements, all one place, <c>items</c>. A new place is added only while the budget lasts.
/// </summary>
internal sealed class NestedTallies
{
    private const string Items = "items";

    private readonly MemberTallies members = new();
    private readonly List<SchemaTally> items = [];

    internal void AddMembers(BodyMembers observed, InferenceBudget budget) =>
        observed.ForEach((name, value) => members.Add(name, value, budget));

    internal void AddElements(IReadOnlyList<IBodyValue> elements, InferenceBudget budget)
    {
        foreach (IBodyValue element in elements)
        {
            ItemsTally(budget)?.Add(element, budget);
        }
    }

    /// <summary>Its schema entries: those of its members, then the items.</summary>
    internal OrderedDictionary<string, IDocumentNode> Schema(int objects)
    {
        var entries = members.Schema(objects);
        foreach (SchemaTally tally in items)
        {
            entries[Items] = tally.Schema();
        }

        return entries;
    }

    internal void Fields(SchemaPath at, int objects, List<InferredField> into)
    {
        members.Fields(at, objects, into);
        foreach (SchemaTally tally in items)
        {
            tally.Unlisted(at.Items(), into);
        }
    }

    internal int HiddenNames(int objects) => members.HiddenNames(objects) + items.Sum(tally => tally.HiddenNames());

    internal void MergeInto(NestedTallies target)
    {
        members.MergeInto(target.members);
        foreach (SchemaTally tally in items)
        {
            tally.MergeInto(target.FirstItems());
        }
    }

    private SchemaTally? ItemsTally(InferenceBudget budget)
    {
        if (items.Count == 0 && budget.Place())
        {
            items.Add(new SchemaTally());
        }

        return items.FirstOrDefault();
    }

    private SchemaTally FirstItems()
    {
        if (items.Count == 0)
        {
            items.Add(new SchemaTally());
        }

        return items[0];
    }
}
