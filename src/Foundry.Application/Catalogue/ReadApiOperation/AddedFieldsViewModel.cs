using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The fields the version in force added to the request of an operation, as the merged comparison that delivered it found
/// them (EP-001-S23, FR-301): that version and each field by its place (<c>body</c>, <c>query</c>…) and its name, as the
/// fields of the operation name it.
/// </summary>
public sealed record AddedFieldsViewModel(string Version, IReadOnlyList<AddedFieldViewModel> Fields)
{
    private const string Request = "request";
    private const string Added = "added";
    private static readonly HashSet<string> FieldKinds = ["property", "parameter"];

    /// <summary>
    /// The fields the merged comparison among <paramref name="comparisons"/> that delivered <paramref name="inForce"/> added to
    /// the request of the operation of that key; none when no kept comparison delivered it, or when it added none there.
    /// </summary>
    public static AddedFieldsViewModel? Of(VersionComparisons comparisons, ApiIdentity inForce, string key)
    {
        var delivered = comparisons.Of(inForce.Name).FirstOrDefault(comparison => comparison.IsMerged() && comparison.Versions().Proposed == inForce.Version);
        var fields = delivered is null ? [] : FieldsAddedTo(VersionComparisonViewModel.Of(delivered), key);
        return fields.Count == 0 ? null : new AddedFieldsViewModel(inForce.Version.Value, fields);
    }

    private static List<AddedFieldViewModel> FieldsAddedTo(VersionComparisonViewModel comparison, string key) =>
        [.. comparison.Operations
            .Where(operation => operation.Key == key)
            .SelectMany(operation => operation.Changes)
            .Where(change => change.Part == Request && change.Sign == Added && FieldKinds.Contains(change.Kind) && change.Location.Count > 1)
            .Select(change => new AddedFieldViewModel(change.Location[0], NameOf(change.Location)))];

    /// <summary>The name of a field as the page names it, its segments joined by a dot, <c>[]</c> stuck to its array (<c>lines[].sku</c>).</summary>
    private static string NameOf(IReadOnlyList<string> location) => string.Join('.', location.Skip(1)).Replace(".[]", "[]", StringComparison.Ordinal);
}

/// <summary>A field added to the request of an operation: where it stands and its name (<c>body</c>, <c>metadata</c>).</summary>
public sealed record AddedFieldViewModel(string Place, string Name);
