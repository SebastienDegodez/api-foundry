using System.Collections;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The shape of a proposed contract, first-class collection (EP-001-S15, FR-107, NFR-02): its operations with their fields
/// and types, in the order the contract gives them; no value observed in the traffic, no count of calls.
/// </summary>
public sealed record ProposedShape(ValueList<ShapeOperation> Operations) : IEnumerable<ShapeOperation>
{
    public IEnumerator<ShapeOperation> GetEnumerator() => Operations.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
