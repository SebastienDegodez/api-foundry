namespace Foundry.Domain.Design;

/// <summary>How many of each <see cref="Omission"/> one consolidation made.</summary>
public sealed class Omissions
{
    private readonly Dictionary<Omission, int> counts = [];

    internal void Add(Omission omission, int count) => counts[omission] = Count(omission) + count;

    public int Count(Omission omission) => counts.GetValueOrDefault(omission, 0);

    /// <summary>The omissions made, in the order of <see cref="Omission"/>, none at zero.</summary>
    public IReadOnlyDictionary<Omission, int> Made()
    {
        var made = new OrderedDictionary<Omission, int>();
        foreach (Omission omission in Enum.GetValues<Omission>().Where(omission => Count(omission) > 0))
        {
            made[omission] = Count(omission);
        }

        return made;
    }
}
