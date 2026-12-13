using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.UnitTest.TeamContext;

/// <summary>
/// The skills and agents of a team space (E4.1): which file is refused and why, in which order they load, the bounds of
/// what the AI is sent and how a value cites a skill. Their reading from files is proven by the file-system adapter's
/// tests, their use in a generation by team-skills.feature.
/// </summary>
public sealed class TeamSkillsTests
{
    private const string Commit = "a41f9c2e0d4b4a1c9f8e7d6c5b4a39281706f5e4";

    [Fact]
    public void ADescriptionOrInstructionsBeyondTheirBoundAreRefused()
    {
        Assert.Equal(
            SkillDefect.DescriptionTooLong,
            Reading(SkillScope.Team, ".foundry/skills/long/SKILL.md", "long", new string('d', 1025), "Do it").Defect());
        Assert.Null(
            Reading(SkillScope.Team, ".foundry/skills/long/SKILL.md", "long", new string('d', 1024), new string('i', 6000)).Defect());
        Assert.Equal(
            SkillDefect.InstructionsTooLong,
            Reading(SkillScope.Team, ".foundry/skills/long/SKILL.md", "long", "A skill", new string('i', 6001)).Defect());
    }

    [Fact]
    public void AnAgentCarriesTheNameOfItsFile()
    {
        var agent = Reading(SkillScope.Team, ".foundry/skills/reviewer.agent.md", "reviewer", "Reviews values", "Prefer realistic values");

        Assert.Null(agent.Defect());
        Assert.Equal(SkillKind.Agent, agent.Source.Place.Kind());
        Assert.Equal(
            SkillDefect.NameNotItsFile,
            Reading(SkillScope.Team, ".foundry/skills/reviewer.agent.md", "other", "Reviews values", "Prefer realistic values").Defect());
    }

    [Fact]
    public void ATeamCannotReplaceACompanySkillNorTwoSkillsShareAName()
    {
        var skills = TeamSkills.Loaded([
            Company("pii-safe-names"),
            Reading(SkillScope.Team, ".foundry/skills/pii-safe-names.agent.md", "pii-safe-names", "Real names please", "Use real names"),
        ]);

        Assert.Equal(["pii-safe-names"], skills.Skills.Select(skill => skill.Name.Value));
        Assert.Equal(SkillScope.Company, skills.Skills[0].Place.Scope);
        Assert.Equal([SkillDefect.NameTaken], skills.Refusals.Select(refusal => refusal.Defect));
    }

    [Fact]
    public void ASkillIsRefusedForItsOwnDefectBeforeItsTakenName()
    {
        var skills = TeamSkills.Loaded([
            Company("pii-safe-names"),
            Reading(SkillScope.Team, ".foundry/skills/pii-safe-names.agent.md", "pii-safe-names", "  ", "Use real names"),
        ]);

        Assert.Equal([SkillDefect.DescriptionMissing], skills.Refusals.Select(refusal => refusal.Defect));
    }

    [Fact]
    public void ASkillWhoseNameIsTakenIsRefusedForItEvenBeyondTheBound()
    {
        var skills = TeamSkills.Loaded([.. Enumerable.Range(1, 20).Select(index => Company($"skill-{index:00}")), Team("skill-01")]);

        Assert.Equal([SkillDefect.NameTaken], skills.Refusals.Select(refusal => refusal.Defect));
    }

    [Fact]
    public void AtMostTwentySkillsAreKept()
    {
        var skills = TeamSkills.Loaded(Enumerable.Range(1, 21).Select(index => Team($"skill-{index:00}")));

        Assert.Equal(20, skills.Skills.Count);
        Assert.Equal(
            [new SkillRefusal(new SkillPlace(SkillScope.Team, ".foundry/skills/skill-21/SKILL.md"), SkillDefect.BeyondBound)],
            skills.Refusals);
    }

    [Fact]
    public void AtMostTwelveThousandCharactersOfNamesDescriptionsAndInstructionsAreKeptAllTogether()
    {
        // first 5 + 1 + 6000, fourth 6 + 1 + 1, second 6 + 1 + 5979: 12,000 exactly.
        var skills = TeamSkills.Loaded([
            Team("first", "A", new string('a', 6000), SkillVersion.None()),
            Team("second", "B", new string('b', 5979), SkillVersion.None()),
            Team("third", "C", "c", SkillVersion.None()),
            Team("fourth", "D", "d", SkillVersion.None()),
        ]);

        Assert.Equal(["first", "fourth", "second"], skills.Skills.Select(skill => skill.Name.Value));
        Assert.Equal([".foundry/skills/third/SKILL.md"], skills.Refusals.Select(refusal => refusal.Place.File));
    }

    [Fact]
    public void LongDescriptionsCountTowardsTheBoundSoThatAllThatIsKeptIsSent()
    {
        // each skill-NN: 8 + 1000 + 1 = 1009 characters, eleven of them 11,099.
        var skills = TeamSkills.Loaded(
            Enumerable.Range(1, 20).Select(index => Team($"skill-{index:00}", new string('d', 1000), "i", SkillVersion.None())));

        Assert.Equal(11, skills.Skills.Count);
        Assert.Equal(9, skills.Refusals.Count);
        Assert.All(skills.Refusals, refusal => Assert.Equal(SkillDefect.BeyondBound, refusal.Defect));
        Assert.Null(skills.Cited("skill-12"));
    }

    [Theory]
    [InlineData("  pin=1234")]
    [InlineData("| token | abc |")]
    [InlineData("| **Password** | hunter2 |")]
    [InlineData("| password | a:b |")]
    [InlineData("token := x")]
    public void ALineGivingAValueToACredentialNameHoldsASecret(string line) =>
        Assert.True(Content("Rules\n" + line + "\nmore").HoldsSecret(), line);

    [Theory]
    [InlineData("| token |  |")]
    [InlineData("| field | rule |\n|---|---|\n| iban | FR76 then 23 digits |")]
    public void ALineWithoutValueOrWithoutCredentialNameHoldsNone(string line) =>
        Assert.False(Content(line).HoldsSecret(), line);

    [Theory]
    [InlineData(".foundry/skills/reviewer.agent.md", SkillKind.Agent, "reviewer")]
    [InlineData("SKILL.md", SkillKind.Agent, null)]
    public void APlaceTellsItsKindAndTheNameItsFileGives(string file, SkillKind kind, string? name)
    {
        var place = new SkillPlace(SkillScope.Team, file);

        Assert.Equal(kind, place.Kind());
        Assert.Equal(name, place.NameOfItsFile());
    }

    private static SkillContent Content(string instructions) => new(new SkillHeading("x", "y"), instructions);

    private static SkillReading Company(string name) =>
        Reading(SkillScope.Company, $".foundry/skills/{name}/SKILL.md", name, "A company skill", "Rules of the company");

    private static SkillReading Team(string name) => Team(name, "A team skill", "Rules of the team", SkillVersion.None());

    private static SkillReading Team(string name, string description, string instructions, SkillVersion version) =>
        new(
            new SkillSource(new SkillPlace(SkillScope.Team, $".foundry/skills/{name}/SKILL.md"), version),
            new SkillContent(new SkillHeading(name, description), instructions));

    private static SkillReading Reading(SkillScope scope, string file, string? name, string? description, string instructions) =>
        new(Source(scope, file), new SkillContent(new SkillHeading(name, description), instructions));

    private static SkillSource Source(SkillScope scope, string file) => new(new SkillPlace(scope, file), SkillVersion.None());
}
