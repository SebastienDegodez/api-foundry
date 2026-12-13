namespace Foundry.Domain.SharedKernel;

/// <summary>
/// The skills and agents a team space applies through its AI, and those refused (E4.1). Loaded company first, then team,
/// each in the order of its files; a reading with a defect is refused naming its file, and so is a skill whose name an
/// earlier one took (<see cref="SkillDefect.NameTaken"/>: a team cannot replace a company skill) or one beyond 20 skills
/// or 12 000 characters of names, descriptions and instructions all together (<see cref="SkillDefect.BeyondBound"/>):
/// all it accepts fits in the prompt, so a skill cited or journaled is always one sent. A refusal never stops a
/// generation.
/// </summary>
public sealed class TeamSkills
{
    internal const int MostSkills = 20;
    internal const int MostCharacters = 12_000;

    private readonly IReadOnlyList<TeamSkill> skills;
    private readonly IReadOnlyList<SkillRefusal> refusals;

    private TeamSkills(IEnumerable<TeamSkill> skills, IEnumerable<SkillRefusal> refusals)
    {
        this.skills = [.. skills];
        this.refusals = [.. refusals];
    }

    public IReadOnlyList<TeamSkill> Skills => skills;

    public IReadOnlyList<SkillRefusal> Refusals => refusals;

    public static TeamSkills None() => new([], []);

    /// <summary>The skills of these readings, the refused ones apart.</summary>
    public static TeamSkills Loaded(IEnumerable<SkillReading> readings) =>
        readings
            .OrderBy(reading => reading.Source.Place.Scope)
            .ThenBy(reading => reading.Source.Place.File, StringComparer.Ordinal)
            .Aggregate(None(), (loaded, reading) => loaded.Adding(reading));

    /// <summary>The skill an AI answer names, when it is one of these; none for any other name: an answer is untrusted.</summary>
    public TeamSkill? Cited(string name) => skills.FirstOrDefault(skill => skill.Name.Value == name);

    private TeamSkills Adding(SkillReading reading) =>
        (reading.Defect() ?? Taken(reading) ?? BeyondBound(reading)) is { } defect
            ? new TeamSkills(skills, [.. refusals, new SkillRefusal(reading.Source.Place, defect)])
            : new TeamSkills([.. skills, new TeamSkill(reading.Source, reading.Content!)], refusals);

    private SkillDefect? Taken(SkillReading reading) =>
        reading.Name() is { } name && Cited(name.Value) is not null ? SkillDefect.NameTaken : null;

    private SkillDefect? BeyondBound(SkillReading reading) =>
        skills.Count >= MostSkills || skills.Sum(skill => skill.Characters()) + reading.Characters() > MostCharacters
            ? SkillDefect.BeyondBound
            : null;
}
