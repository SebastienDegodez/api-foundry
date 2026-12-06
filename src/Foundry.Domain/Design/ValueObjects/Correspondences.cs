using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>The names that bind flows to one API, in the order of their rules.</summary>
public sealed class Correspondences
{
    private readonly ValueList<Correspondence> values;

    public Correspondences(IEnumerable<Correspondence> values)
    {
        this.values = [.. values];
    }

    public IEnumerable<Correspondence> Stream() => values;

    public override bool Equals(object? obj) => obj is Correspondences same && values.Equals(same.values);

    public override int GetHashCode() => values.GetHashCode();
}
