using System.Collections;

namespace Foundry.Domain.Catalogue;

/// <summary>The operations a notice names, first-class collection (FR-303).</summary>
public sealed class NoticedOperations : IEnumerable<NoticedOperation>
{
    private readonly IReadOnlyList<NoticedOperation> operations;

    private NoticedOperations(IEnumerable<NoticedOperation> operations)
    {
        this.operations = [.. operations];
    }

    public static NoticedOperations Of(IEnumerable<NoticedOperation> operations) => new(operations);

    public IEnumerator<NoticedOperation> GetEnumerator() => operations.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
