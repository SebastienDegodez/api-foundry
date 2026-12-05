using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Contract;

/// <summary>
/// Every <c>$ref</c> a contract writes, in contract order, and the JSON pointers it declares
/// (<c>#/components/schemas/Address</c>) (E1.9).
/// </summary>
public sealed class ContractReferences
{
    private const int Close = 2;
    private const int Longest = 256;

    private readonly ValueList<Reference> written;
    private readonly HashSet<string> declared;

    public ContractReferences(IEnumerable<Reference> written, IEnumerable<string> declared)
    {
        this.written = new ValueList<Reference>(written);
        this.declared = [.. declared];
    }

    public IReadOnlyList<Reference> Written => written;

    /// <summary>
    /// The local references whose pointer the document does not declare; a reference to another file is not judged, it
    /// needs that file.
    /// </summary>
    public IReadOnlyList<Reference> Unresolved() =>
        [.. written.Where(reference => reference.IsLocal()).Where(reference => !declared.Contains(reference.Target))];

    /// <summary>
    /// The one declared pointer of the same kind as this reference whose name is closest to it, at most
    /// <see cref="Close"/> letters away (<c>#/components/schemas/Address</c> for <c>#/components/schemas/Adress</c>);
    /// none when no pointer is that close, or two are equally close. A pointer longer than <see cref="Longest"/>
    /// characters is never weighed, nor one whose length differs by more than <see cref="Close"/>: the distance of two
    /// names is at least the difference of their lengths, and weighing is quadratic in their lengths.
    /// </summary>
    public string? ClosestDeclared(string target)
    {
        var kind = target[..(target.LastIndexOf('/') + 1)];
        var closest = declared
            .Where(pointer => target.Length <= Longest && pointer.Length <= Longest)
            .Where(pointer => Math.Abs(pointer.Length - target.Length) <= Close)
            .Where(pointer => Sibling(pointer, kind))
            .GroupBy(pointer => new SpellingDistance(target, pointer).Letters())
            .OrderBy(group => group.Key)
            .FirstOrDefault();
        return closest is { Key: <= Close } && closest.Count() == 1 ? closest.First() : null;
    }

    private static bool Sibling(string pointer, string kind) =>
        pointer.StartsWith(kind, StringComparison.Ordinal) && pointer.Length > kind.Length && pointer.IndexOf('/', kind.Length) < 0;
}
