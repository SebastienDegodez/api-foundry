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
/// <remarks>Each written form is matched at the start of the origin text, <c>\A(?:…)</c>.</remarks>
public static partial class OriginKinds
{
    private static readonly Dictionary<OriginKind, decimal> Weights =
        new()
        {
            [OriginKind.Reviewer] = 1.00m,
            [OriginKind.Technique] = 1.00m,
            [OriginKind.Arazzo] = 1.00m,
            [OriginKind.Expression] = 1.00m,
            [OriginKind.Contract] = 1.00m,
            [OriginKind.Gherkin] = 0.90m,
            [OriginKind.Dictionary] = 0.80m,
            [OriginKind.Memory] = 0.70m,
            [OriginKind.Traffic] = 0.70m,
            [OriginKind.Dispatch] = 0.60m,
            [OriginKind.Generator] = 0.60m,
            [OriginKind.AiSkill] = 0.50m,
            [OriginKind.Ai] = 0.40m,
            [OriginKind.Masked] = 0.00m,
            [OriginKind.Unknown] = 0.00m,
        };

    /// <summary>The kind an origin text starts as; <see cref="OriginKind.Unknown"/> when none matches.</summary>
    public static OriginKind Of(string origin)
    {
        return Enum.GetValues<OriginKind>().FirstOrDefault(
            kind => kind.Written().IsMatch(origin), OriginKind.Unknown);
    }

    /// <summary>Whether an item of this origin needs a person's eyes.</summary>
    public static bool NeedsAPerson(this OriginKind kind) =>
        kind is OriginKind.AiSkill or OriginKind.Ai or OriginKind.Masked or OriginKind.Unknown;

    /// <summary>Whether an AI wrote it.</summary>
    public static bool ByAi(this OriginKind kind) => kind is OriginKind.AiSkill or OriginKind.Ai;

    /// <summary>The weight of this origin in the confidence score.</summary>
    public static decimal Weight(this OriginKind kind) => Weights[kind];

    /// <summary>The kebab-case text of the kind: <c>ai-skill</c>.</summary>
    public static string Text(this OriginKind kind) => EnumCodes.Kebab(kind.ToString());

    private static Regex Written(this OriginKind kind) => kind switch
    {
        OriginKind.Reviewer => WrittenReviewer,
        OriginKind.Technique => WrittenTechnique,
        OriginKind.Arazzo => WrittenArazzo,
        OriginKind.Expression => WrittenExpression,
        OriginKind.Contract => WrittenContract,
        OriginKind.Gherkin => WrittenGherkin,
        OriginKind.Dictionary => WrittenDictionary,
        OriginKind.Memory => WrittenMemory,
        OriginKind.Traffic => WrittenTraffic,
        OriginKind.Dispatch => WrittenDispatch,
        OriginKind.Generator => WrittenGenerator,
        OriginKind.AiSkill => WrittenAiSkill,
        OriginKind.Ai => WrittenAi,
        OriginKind.Masked => WrittenMasked,
        OriginKind.Unknown => WrittenUnknown,
        _ => throw new KeyNotFoundException(kind.ToString()),
    };

    [GeneratedRegex(@"\A(?:reviewer$)", RegexOptions.CultureInvariant)]
    private static partial Regex WrittenReviewer { get; }

    [GeneratedRegex(@"\A(?:technique \S)", RegexOptions.CultureInvariant)]
    private static partial Regex WrittenTechnique { get; }

    [GeneratedRegex(@"\A(?:arazzo \S)", RegexOptions.CultureInvariant)]
    private static partial Regex WrittenArazzo { get; }

    [GeneratedRegex(@"\A(?:microcks expression$)", RegexOptions.CultureInvariant)]
    private static partial Regex WrittenExpression { get; }

    [GeneratedRegex(@"\A(?:contract$)", RegexOptions.CultureInvariant)]
    private static partial Regex WrittenContract { get; }

    [GeneratedRegex(@"\A(?:gherkin \S)", RegexOptions.CultureInvariant)]
    private static partial Regex WrittenGherkin { get; }

    [GeneratedRegex(@"\A(?:dictionary \S)", RegexOptions.CultureInvariant)]
    private static partial Regex WrittenDictionary { get; }

    [GeneratedRegex(@"\A(?:memory \S)", RegexOptions.CultureInvariant)]
    private static partial Regex WrittenMemory { get; }

    [GeneratedRegex(@"\A(?:traffic$)", RegexOptions.CultureInvariant)]
    private static partial Regex WrittenTraffic { get; }

    [GeneratedRegex(@"\A(?:dispatch key$)", RegexOptions.CultureInvariant)]
    private static partial Regex WrittenDispatch { get; }

    [GeneratedRegex(@"\A(?:[a-z][A-Za-z0-9_.-]* v[1-9][0-9]*$)", RegexOptions.CultureInvariant)]
    private static partial Regex WrittenGenerator { get; }

    [GeneratedRegex(@"\A(?:ai \S+ \S+ skill \S+@\S+$)", RegexOptions.CultureInvariant)]
    private static partial Regex WrittenAiSkill { get; }

    [GeneratedRegex(@"\A(?:ai \S+ \S+(?: skill \S+)?$)", RegexOptions.CultureInvariant)]
    private static partial Regex WrittenAi { get; }

    [GeneratedRegex(@"\A(?:traffic masked$)", RegexOptions.CultureInvariant)]
    private static partial Regex WrittenMasked { get; }

    [GeneratedRegex(@"\A(?:(?!))", RegexOptions.CultureInvariant)]
    private static partial Regex WrittenUnknown { get; }
}
