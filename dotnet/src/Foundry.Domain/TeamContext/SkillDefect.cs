using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// Why a skill or an agent is refused (E4.1), in the order a reading is checked: the first defect found names the
/// refusal, its reason the code the screen shows in the person's language. <see cref="NameTaken"/> and
/// <see cref="BeyondBound"/> are found by <see cref="TeamSkills"/>, among the others. A Java enum with a predicate per
/// constant, so a class with one instance per defect.
/// </summary>
public sealed class SkillDefect
{
    private const int LongestDescription = 1024;
    private const int LongestInstructions = 6000;

    private readonly Func<SkillReading, bool> found;

    private SkillDefect(string reason, Func<SkillReading, bool> found)
    {
        Reason = reason;
        this.found = found;
    }

    public static SkillDefect FileNotReadable { get; } = new("SkillFileNotReadable", reading => reading.Content is null);

    public static SkillDefect NameMissing { get; } =
        new("SkillNameMissing", reading => Text(reading.Heading()?.Name) is null);

    public static SkillDefect NameInvalid { get; } = new("SkillNameInvalid", reading => reading.Name() is null);

    public static SkillDefect NameNotItsFile { get; } =
        new("SkillNameNotItsFile", reading => reading.Name()?.Value != reading.Source.Place.NameOfItsFile());

    public static SkillDefect DescriptionMissing { get; } =
        new("SkillDescriptionMissing", reading => Text(reading.Heading()?.Description) is null);

    public static SkillDefect DescriptionTooLong { get; } =
        new("SkillDescriptionTooLong", reading => (Text(reading.Heading()?.Description) ?? "").Length > LongestDescription);

    public static SkillDefect InstructionsMissing { get; } =
        new("SkillInstructionsMissing", reading => reading.Instructions().Length == 0);

    public static SkillDefect InstructionsTooLong { get; } =
        new("SkillInstructionsTooLong", reading => reading.Instructions().Length > LongestInstructions);

    public static SkillDefect HoldsControlCharacter { get; } =
        new("SkillHoldsControlCharacter", reading => reading.Content?.HoldsControlCharacter() == true);

    public static SkillDefect HoldsSecret { get; } =
        new("SkillHoldsSecret", reading => reading.Content?.HoldsSecret() == true);

    public static SkillDefect NameTaken { get; } = new("SkillNameTaken", _ => false);

    public static SkillDefect BeyondBound { get; } = new("SkillsBeyondBound", _ => false);

    /// <summary>Every defect, in the order a reading is checked.</summary>
    public static IReadOnlyList<SkillDefect> All { get; } =
    [
        FileNotReadable, NameMissing, NameInvalid, NameNotItsFile, DescriptionMissing, DescriptionTooLong,
        InstructionsMissing, InstructionsTooLong, HoldsControlCharacter, HoldsSecret, NameTaken, BeyondBound,
    ];

    /// <summary>The code of the refusal: <c>SkillDescriptionMissing</c>.</summary>
    public string Reason { get; }

    internal bool FoundIn(SkillReading reading) => found(reading);

    private static string? Text(string? value) =>
        value is null || PlainText.Strip(value) is not { Length: > 0 } stripped ? null : stripped;
}
