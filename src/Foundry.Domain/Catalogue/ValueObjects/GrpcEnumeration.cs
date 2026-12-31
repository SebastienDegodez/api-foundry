using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>An enumeration of a <c>.proto</c> file: its full name, and its values.</summary>
public sealed record GrpcEnumeration(GrpcNaming Naming, ValueList<GrpcValue> Values)
{
    /// <summary>What a page writes around an enumeration.</summary>
    private const int Wrapping = 60;

    public string Name() => Naming.Name;

    /// <summary>The characters a page writes of it, then of each of its values.</summary>
    internal IEnumerable<long> Weights() => Values.Select(value => value.Weight()).Prepend(Naming.Weight() + Wrapping);

    /// <summary>The value an example takes: the first one in use whose number is not zero, which says that none was chosen; else the first one.</summary>
    internal string? Example() =>
        Values.OrderBy(value => value.Naming.Words.Deprecated).ThenBy(value => value.Number == 0).Select(value => value.Naming.Name).FirstOrDefault();
}
