namespace Foundry.Domain.Design;

/// <summary>How many of each <see cref="CoverageOmission"/> one measure made.</summary>
public sealed class CoverageOmissions
{
    private readonly Dictionary<CoverageOmission, int> counts = [];

    internal void Add(CoverageOmission omission, int count) => counts[omission] = Count(omission) + count;

    internal int Count(CoverageOmission omission) => counts.GetValueOrDefault(omission, 0);

    /// <summary>The omissions made, in the order of <see cref="CoverageOmission"/>, none at zero.</summary>
    public IReadOnlyDictionary<CoverageOmission, int> Made()
    {
        var made = new OrderedDictionary<CoverageOmission, int>();
        foreach (CoverageOmission omission in Enum.GetValues<CoverageOmission>().Where(omission => Count(omission) > 0))
        {
            made[omission] = Count(omission);
        }

        return made;
    }
}
