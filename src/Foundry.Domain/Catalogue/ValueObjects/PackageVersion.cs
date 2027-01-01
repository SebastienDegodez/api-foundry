using System.Globalization;
using System.Text.RegularExpressions;

namespace Foundry.Domain.Catalogue;

/// <summary>The version a <c>.proto</c> package ends with: <c>v2</c>, or <c>v2beta1</c>, a rehearsal of it, after <c>v2alpha3</c>.</summary>
internal sealed partial record PackageVersion(int Major, (int Stage, int Rank) Rehearsal) : IComparable<PackageVersion>
{
    private static readonly string[] Stages = ["alpha", "beta", string.Empty];

    /// <summary>None for a name that numbers nothing: <c>payments</c>, <c>v2test</c>.</summary>
    internal static PackageVersion? Of(string name) => Written().Match(name) is { Success: true } written
        ? new(Number(written.Groups["major"]), (Array.IndexOf(Stages, written.Groups["stage"].Value), Number(written.Groups["rank"])))
        : null;

    public int CompareTo(PackageVersion? other) => other is null ? 1 : (Major, Rehearsal).CompareTo((other.Major, other.Rehearsal));

    private static int Number(Group digits) => digits.Success ? int.Parse(digits.Value, CultureInfo.InvariantCulture) : 0;

    [GeneratedRegex("^v(?<major>[0-9]{1,9})((?<stage>alpha|beta)(?<rank>[0-9]{1,9})?)?\\z", RegexOptions.CultureInvariant)]
    private static partial Regex Written();
}
