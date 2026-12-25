using System.Globalization;
using System.Text.RegularExpressions;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The version an SDK gives itself (EP-007), its own and not the one of its contract: three numbers (<c>1.4.0</c>), and the mark
/// of a version before its release (<c>-beta.1</c>) when the team wrote one. Build metadata (<c>+sha</c>) is not kept: it orders nothing.
/// </summary>
public sealed partial record SdkVersion
{
    private readonly ValueList<int> numbers;
    private readonly string prerelease;

    private SdkVersion(IEnumerable<int> numbers, string prerelease)
    {
        this.numbers = [.. numbers];
        this.prerelease = prerelease;
    }

    /// <summary>The version an SDK is initialised with, and the one a project that states none builds: <c>1.0.0</c>.</summary>
    public static SdkVersion First { get; } = new([1, 0, 0], string.Empty);

    /// <summary>The version as a project states it: <c>1.4.0</c>.</summary>
    public string Value => string.Join('.', numbers) + prerelease;

    /// <summary>The version this text states, its missing numbers 0 (<c>1.3</c> is <c>1.3.0</c>); none for any other text, a fourth number included.</summary>
    public static SdkVersion? Of(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var stated = Semantic().Match(text.Trim());
        return stated.Success
            ? new SdkVersion(stated.Groups["number"].Captures.Select(number => int.Parse(number.Value, CultureInfo.InvariantCulture)).Concat([0, 0]).Take(3), stated.Groups["prerelease"].Value)
            : null;
    }

    /// <summary>
    /// The next version: this number raised, those after it 0. A version before its release that already raised it becomes that
    /// release: <c>2.0.0-beta.1</c> is followed by <c>2.0.0</c>, whatever changed.
    /// </summary>
    public SdkVersion Raised(SdkBump bump) => Announces(bump)
        ? new SdkVersion(numbers, string.Empty)
        : new SdkVersion(numbers.Take((int)bump).Append(numbers[(int)bump] + 1).Concat([0, 0]).Take(3), string.Empty);

    /// <summary>Whether its numbers are below those of this one.</summary>
    public bool IsBelow(SdkVersion other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return numbers.Zip(other.numbers, (mine, its) => mine.CompareTo(its)).FirstOrDefault(order => order != 0) < 0;
    }

    /// <summary>Whether it is a version before the release of the one this bump calls for.</summary>
    private bool Announces(SdkBump bump) => prerelease.Length > 0 && numbers.Skip((int)bump + 1).All(number => number == 0);

    [GeneratedRegex(@"^(?<number>[0-9]{1,9})(\.(?<number>[0-9]{1,9})){0,2}(?<prerelease>-[0-9A-Za-z-]+(\.[0-9A-Za-z-]+)*)?(\+[0-9A-Za-z.-]+)?$", RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture)]
    private static partial Regex Semantic();
}
