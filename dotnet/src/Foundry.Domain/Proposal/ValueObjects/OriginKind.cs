using System.Text.RegularExpressions;

namespace Foundry.Domain.Proposal;

/// <summary>
/// The kind of a value's origin, read from its text (E1.8), and its fixed weight in the confidence score
/// <c>confidence.origins v1</c> (E4.6, H2): the ranks of PRD §9 weigh less and less, from the contract to the AI; a
/// value a person wrote, the value a technique sets on the field it varies, the value an existing Arazzo workflow
/// states for a step (<c>arazzo &lt;expression&gt;</c>: an identifier an earlier step's example answers, a
/// criterion, a value the step writes; E3.8) and a Microcks expression weigh as the contract; a value copied from an
/// observed call is real but nobody checked it, and weighs as the promoted memory; an AI value that applied a
/// versioned skill of the company or the team (<c>ai copilot-cli gpt-4.1 skill payments-iban-rules@a41f9c2</c>,
/// E4.1) weighs a little more than one that applied none or cited a skill without its commit, which nobody can trace
/// to a version. A masked value left to complete, and an origin no kind writes, weigh nothing. Declared from the
/// heaviest to the lightest.
/// </summary>
public enum OriginKind
{
    Reviewer,
    Technique,
    Arazzo,
    Expression,
    Contract,
    Gherkin,
    Dictionary,
    Memory,
    Traffic,
    Dispatch,
    Generator,
    AiSkill,
    Ai,
    Masked,
    Unknown,
}

/// <summary>The written forms, weights and standing of the <see cref="OriginKind"/> values.</summary>
public static class OriginKinds
{
    private const string NonSpace = @"[^ \t\n\x0B\f\r]";

    /// <summary>Java's <c>$</c>: also before a final <c>\r\n</c>, <c>\r</c>, <c>\u0085</c>, U+2028 or U+2029.</summary>
    private const string End = "(?=(?:\r\n|[\n\r\u0085\u2028\u2029])?\\z)";

    private static readonly Dictionary<OriginKind, (Regex Written, decimal Weight)> Definitions =
        new()
        {
            [OriginKind.Reviewer] = (Written("reviewer" + End), 1.00m),
            [OriginKind.Technique] = (Written("technique " + NonSpace), 1.00m),
            [OriginKind.Arazzo] = (Written("arazzo " + NonSpace), 1.00m),
            [OriginKind.Expression] = (Written("microcks expression" + End), 1.00m),
            [OriginKind.Contract] = (Written("contract" + End), 1.00m),
            [OriginKind.Gherkin] = (Written("gherkin " + NonSpace), 0.90m),
            [OriginKind.Dictionary] = (Written("dictionary " + NonSpace), 0.80m),
            [OriginKind.Memory] = (Written("memory " + NonSpace), 0.70m),
            [OriginKind.Traffic] = (Written("traffic" + End), 0.70m),
            [OriginKind.Dispatch] = (Written("dispatch key" + End), 0.60m),
            [OriginKind.Generator] = (Written("[a-z][A-Za-z0-9_.-]* v[1-9][0-9]*" + End), 0.60m),
            [OriginKind.AiSkill] = (Written("ai " + NonSpace + "+ " + NonSpace + "+ skill " + NonSpace + "+@" + NonSpace + "+" + End), 0.50m),
            [OriginKind.Ai] = (Written("ai " + NonSpace + "+ " + NonSpace + "+(?: skill " + NonSpace + "+)?" + End), 0.40m),
            [OriginKind.Masked] = (Written("traffic masked" + End), 0.00m),
            [OriginKind.Unknown] = (Written("(?!)"), 0.00m),
        };

    /// <summary>The kind an origin text starts as; <see cref="OriginKind.Unknown"/> when none matches.</summary>
    public static OriginKind Of(string origin)
    {
        return Enum.GetValues<OriginKind>().FirstOrDefault(
            kind => Definitions[kind].Written.IsMatch(origin), OriginKind.Unknown);
    }

    /// <summary>Whether an item of this origin needs a person's eyes.</summary>
    public static bool NeedsAPerson(this OriginKind kind) =>
        kind is OriginKind.AiSkill or OriginKind.Ai or OriginKind.Masked or OriginKind.Unknown;

    /// <summary>Whether an AI wrote it.</summary>
    public static bool ByAi(this OriginKind kind) => kind is OriginKind.AiSkill or OriginKind.Ai;

    /// <summary>The weight of this origin in the confidence score.</summary>
    public static decimal Weight(this OriginKind kind) => Definitions[kind].Weight;

    /// <summary>The kebab-case text of the kind: <c>ai-skill</c>.</summary>
    public static string Text(this OriginKind kind) => EnumCodes.Kebab(kind.ToString());

    private static Regex Written(string pattern) => new(@"\A(?:" + pattern + ")", RegexOptions.CultureInvariant);
}
