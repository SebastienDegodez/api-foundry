using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>The fields of the bodies of an operation of a proposed contract, in the order the consolidation gave them.</summary>
public sealed record ProposedFields
{
    private readonly ValueList<ProposedField> fields;

    public ProposedFields(IEnumerable<ProposedField> fields)
    {
        this.fields = [.. fields];
    }

    /// <summary>Each field as the reader shows or keeps it, in order.</summary>
    public IReadOnlyList<TView> Map<TView>(Func<ProposedField, TView> view)
    {
        return [.. fields.Select(view)];
    }
}
