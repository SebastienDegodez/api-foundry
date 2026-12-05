namespace Foundry.Domain.Contract;

/// <summary>A category of the OWASP API Security Top 10, 2023 edition, a security rule is inspired by (E1.18).</summary>
public sealed class OwaspCategory
{
    private const string Edition = ":2023";

    private readonly int number;

    private OwaspCategory(int number) => this.number = number;

    /// <summary>The ten categories, <c>API1:2023</c> to <c>API10:2023</c>.</summary>
    public static IReadOnlyList<OwaspCategory> All { get; } = [.. Enumerable.Range(1, 10).Select(number => new OwaspCategory(number))];

    public static OwaspCategory Api1 => All[0];

    public static OwaspCategory Api2 => All[1];

    public static OwaspCategory Api3 => All[2];

    public static OwaspCategory Api4 => All[3];

    public static OwaspCategory Api5 => All[4];

    public static OwaspCategory Api6 => All[5];

    public static OwaspCategory Api7 => All[6];

    public static OwaspCategory Api8 => All[7];

    public static OwaspCategory Api9 => All[8];

    public static OwaspCategory Api10 => All[9];

    /// <summary>The category as a finding names it: <c>API2:2023</c>.</summary>
    public string Identifier => "API" + number + Edition;
}
