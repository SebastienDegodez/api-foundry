using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>The JSON types a field was seen with, in the order the consolidation gave them.</summary>
public sealed record FieldTypes
{
    private readonly ValueList<FieldType> types;

    public FieldTypes(IEnumerable<FieldType> types)
    {
        this.types = [.. types];
    }

    /// <summary>The names of the types, <c>string</c>.</summary>
    public IReadOnlyList<string> Names()
    {
        return [.. types.Select(type => type.Name)];
    }
}
