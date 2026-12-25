using System.Collections;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The versions of an API that were in force (FR-301): the oldest first, the one in force last. A
/// version Microcks no longer holds stays known; one only proposed is not. They follow their numbers when each is written as
/// dotted numbers, otherwise the merges that brought them.
/// </summary>
public sealed class KnownVersions : IEnumerable<ApiVersion>
{
    private readonly IReadOnlyList<ApiVersion> versions;

    private KnownVersions(IEnumerable<ApiVersion> versions)
    {
        this.versions = [.. versions];
    }

    /// <summary>These versions, each brought on the date <paramref name="broughtAt"/> gives it; <paramref name="served"/>, when known, is the one in force.</summary>
    internal static KnownVersions Of(IEnumerable<ApiVersion> versions, ApiVersion? served, Func<ApiVersion, DateTimeOffset> broughtAt)
    {
        IReadOnlyList<ApiVersion> known = [.. versions.Distinct()];
        var byNumbers = known.All(version => NumberedVersion.Of(version) is not null);
        Comparison<ApiVersion> order = byNumbers
            ? (one, other) => NumberedVersion.Of(one)!.CompareTo(NumberedVersion.Of(other)!)
            : (one, other) => broughtAt(one).CompareTo(broughtAt(other));
        return new(known
            .OrderBy(version => version == served)
            .ThenBy(version => version, Comparer<ApiVersion>.Create(order))
            .ThenBy(version => version.Value, StringComparer.Ordinal));
    }

    /// <summary>The version in force; none when no version is known.</summary>
    public ApiVersion? InForce => versions is [.., var last] ? last : null;

    /// <summary>
    /// The version a reader writes so: as the contract writes it, or but for the spaces around it and a <c>v</c> before its first
    /// digit; none for any other text, a blank one included.
    /// </summary>
    public ApiVersion? Written(string text) =>
        versions.FirstOrDefault(version => version.Value == text) ?? versions.FirstOrDefault(version => Bare(version.Value) == Bare(text));

    /// <summary>Whether this version was in force.</summary>
    internal bool Hold(ApiVersion version) => versions.Contains(version);

    /// <summary>Whether <paramref name="version"/> is <paramref name="since"/> or came after it.</summary>
    internal bool FollowOrAre(ApiVersion since, ApiVersion version) => versions.SkipWhile(known => known != since).Contains(version);

    public IEnumerator<ApiVersion> GetEnumerator() => versions.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private static string Bare(string text)
    {
        var trimmed = text.Trim();
        return trimmed is ['v' or 'V', >= '0' and <= '9', ..] ? trimmed[1..] : trimmed;
    }
}
