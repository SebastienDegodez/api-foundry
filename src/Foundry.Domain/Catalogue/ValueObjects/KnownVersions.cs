using System.Collections;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The versions of an API that were in force (FR-301), and the one that is: a version Microcks no longer holds stays known, one only
/// proposed is not. They are ranked by their numbers when each is written as dotted numbers, otherwise, or when their numbers are equal,
/// in the order they came in force. Read one by one, the version in force comes last, even when a later one was retired.
/// </summary>
public sealed class KnownVersions : IEnumerable<ApiVersion>
{
    private readonly List<ApiVersion> ranked;

    private KnownVersions(IEnumerable<ApiVersion> ranked, ApiVersion inForce)
    {
        this.ranked = [.. ranked];
        InForce = inForce;
    }

    /// <summary>The version in force, one of them.</summary>
    public ApiVersion InForce { get; }

    /// <summary>These versions, given in the order they came in force, and the one in force.</summary>
    internal static KnownVersions Of(IEnumerable<ApiVersion> past, ApiVersion inForce)
    {
        IReadOnlyList<ApiVersion> known = [.. past.Append(inForce).Distinct()];
        return new(known.All(version => NumberedVersion.Of(version) is not null) ? known.OrderBy(version => NumberedVersion.Of(version)!, NumberedVersion.Ascending) : known, inForce);
    }

    /// <summary>
    /// The version a reader writes so: as the contract writes it, or but for the spaces around it and a <c>v</c> before its first
    /// digit; none for any other text, a blank one included.
    /// </summary>
    public ApiVersion? Written(string text) =>
        ranked.Find(version => version.Value == text) ?? ranked.Find(version => Bare(version.Value) == Bare(text));

    /// <summary>The version ranked just before the one in force; none when nothing is known before it.</summary>
    internal ApiVersion? BeforeInForce() => ranked.TakeWhile(version => version != InForce).LastOrDefault();

    /// <summary>Whether this version was in force.</summary>
    internal bool Hold(ApiVersion version) => ranked.Contains(version);

    /// <summary>
    /// Whether this step is on the way from <paramref name="since"/> to the version in force, which only goes forward: neither the fix of an
    /// older version, compared with the one in force, nor a version retired since.
    /// </summary>
    internal bool GoThrough(ComparedVersions step, ApiVersion since) =>
        Rank(since) <= Rank(step.Current) && Rank(step.Current) <= Rank(step.Proposed) && Rank(step.Proposed) <= Rank(InForce);

    /// <summary>Whether the version in force is one before this one, which was retired.</summary>
    internal bool WentBackFrom(ApiVersion version) => Rank(InForce) < Rank(version);

    public IEnumerator<ApiVersion> GetEnumerator() => ranked.Where(version => version != InForce).Append(InForce).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>The place of a version among them; below every place for one that was not in force.</summary>
    private int Rank(ApiVersion version) => ranked.IndexOf(version);

    private static string Bare(string text)
    {
        var trimmed = text.Trim();
        return trimmed is ['v' or 'V', >= '0' and <= '9', ..] ? trimmed[1..] : trimmed;
    }
}
