using System.Collections;

namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The changes between the contract an SDK is generated from on its main branch and the one in force, however many versions apart,
/// as a collection of its own (EP-007); or that they could not be classified.
/// </summary>
public sealed class SdkChanges : IEnumerable<SdkChange>
{
    private readonly IReadOnlyList<SdkChange> changes;

    private SdkChanges(IEnumerable<SdkChange> changes, bool classified)
    {
        this.changes = [.. changes];
        IsClassified = classified;
    }

    /// <summary>Contracts that could not be compared: one of them is missing, unreadable or too large.</summary>
    public static SdkChanges Unclassified { get; } = new([], classified: false);

    public bool IsClassified { get; }

    public static SdkChanges Of(IEnumerable<SdkChange> changes) => new(changes, classified: true);

    /// <summary>The number these changes raise; the major one when they are not known, since one may break a consumer.</summary>
    public SdkBump Bump() => this switch
    {
        { IsClassified: false } => SdkBump.Major,
        _ when changes.Any(change => change.IsBreaking()) => SdkBump.Major,
        _ when changes.Count > 0 => SdkBump.Minor,
        _ => SdkBump.Patch,
    };

    public IEnumerator<SdkChange> GetEnumerator() => changes.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
