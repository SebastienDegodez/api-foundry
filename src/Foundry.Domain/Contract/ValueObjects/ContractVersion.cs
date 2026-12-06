namespace Foundry.Domain.Contract;

/// <summary>
/// The version a contract gives itself, as written in <c>info.version</c> (E1.14). Numbered when it is one to three
/// numbers separated by dots: its next version keeps its numbering (<c>1.3</c> → <c>2.0</c>, <c>1.3.0</c> →
/// <c>1.4.0</c>), and a patch has three numbers (<c>1.3</c> → <c>1.3.1</c>). A version that is not numbered
/// (<c>v1</c>, <c>1.3.0-beta</c>) has no next version.
/// </summary>
public sealed record ContractVersion
{
    /// <summary>The reason given when the version is absent.</summary>
    public const string Absent = "contract-version-is-empty-never-absent";

    private const int LongestNumber = 9;
    private const int MostNumbers = 3;

    public ContractVersion(string text) => Text = text ?? throw new ArgumentNullException(nameof(text), Absent);

    public string Text { get; }

    /// <summary>The next version this bump calls for, when this one is numbered.</summary>
    public ContractVersion? Next(VersionBump bump) => IsNumbered ? Bumped(Numbers, bump) : null;

    private bool IsNumbered =>
        Text.Split('.') is { Length: >= 1 and <= MostNumbers } parts && parts.All(IsNumber);

    private int[] Numbers => [.. Text.Split('.').Select(int.Parse)];

    private static bool IsNumber(string part) =>
        part.Length is >= 1 and <= LongestNumber && part.All(char.IsAsciiDigit);

    private static ContractVersion Bumped(int[] numbers, VersionBump bump)
    {
        var length = Math.Max(numbers.Length, (int)bump + 1);
        return new ContractVersion(string.Join('.', Enumerable.Range(0, length).Select(at => Number(numbers, (int)bump, at))));
    }

    private static int Number(int[] numbers, int bumped, int at) =>
        at > bumped ? 0 : numbers.Skip(at).FirstOrDefault() + (at == bumped ? 1 : 0);
}
