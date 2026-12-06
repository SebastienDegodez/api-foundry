using Foundry.Application.Design;
using Foundry.Domain.TeamContext;

namespace Foundry.UnitTest.Design;

/// <summary>The skill an AI call's journal names (§11 Audit, E4.1). Port of AiCallSkillsTest.java.</summary>
public sealed class AiCallSkillsTests
{
    private const string Commit = "a41f9c2e0d4b4a1c9f8e7d6c5b4a39281706f5e4";

    [Fact]
    public void WithoutSkillTheCallIsFoundrysOwnGapFilling() =>
        Assert.Equal("gap-filling", AiCallSkills.Of(TeamSkills.None()));

    [Fact]
    public void TheSkillsSentAreNamedWithTheirCommit() =>
        Assert.Equal(
            "acme-contract-numbers, payments-iban-rules@a41f9c2",
            AiCallSkills.Of(TeamSkills.Loaded([Skill(SkillScope.Company, "acme-contract-numbers", ""), Skill(SkillScope.Team, "payments-iban-rules", Commit)])));

    [Fact]
    public void ManySkillsAreCutWithinTheBoundNamingHowManyMore()
    {
        var skills = TeamSkills.Loaded(
            Enumerable.Range(0, 20).Select(index => Skill(SkillScope.Team, "skill-" + index + "-" + new string('x', 40), Commit)));

        var named = AiCallSkills.Of(skills);

        Assert.True(named.Length <= AiCallSkills.Longest, named.Length + " " + named);
        Assert.EndsWith(" … and 12 more", named, StringComparison.Ordinal);
        Assert.StartsWith("skill-0-", named, StringComparison.Ordinal);
    }

    [Fact]
    public void SkillsOfExactlyTheBoundAreAllNamedAndOneCharacterMoreCutsThem()
    {
        Assert.Equal(AiCallSkills.Longest, AiCallSkills.Of(SevenSkills(60)).Length);
        Assert.EndsWith(" … and 1 more", AiCallSkills.Of(SevenSkills(61)), StringComparison.Ordinal);
        Assert.True(AiCallSkills.Of(SevenSkills(61)).Length <= AiCallSkills.Longest);
    }

    [Theory]
    [InlineData(34, " … and 2 more", 496)]
    [InlineData(35, " … and 3 more", 460)]
    public void ASkillIsKeptWhenItsCitationFitsExactlyInTheRoomLeftBeforeTheMoreMention(int eighth, string ending, int keptLength)
    {
        var skills = TeamSkills.Loaded(
            Enumerable.Range(0, 7).Select(index => Skill(SkillScope.Team, (char)('a' + index) + new string('x', 63), ""))
                .Append(Skill(SkillScope.Team, "h" + new string('x', eighth - 1), ""))
                .Concat(Enumerable.Range(0, 2).Select(index => Skill(SkillScope.Team, (char)('i' + index) + new string('x', 63), ""))));

        var named = AiCallSkills.Of(skills);

        Assert.Equal(keptLength + ending.Length, named.Length);
        Assert.EndsWith(ending, named, StringComparison.Ordinal);
    }

    /// <summary>Six names of 64 characters and one of the given length, each cited with a commit.</summary>
    private static TeamSkills SevenSkills(int last)
    {
        var skills = Enumerable.Range(0, 6)
            .Select(index => Skill(SkillScope.Team, (char)('a' + index) + new string('x', 63), Commit))
            .ToList();
        skills.Add(Skill(SkillScope.Team, "z" + new string('x', last - 1), Commit));
        return TeamSkills.Loaded(skills);
    }

    private static SkillReading Skill(SkillScope scope, string name, string commit) =>
        new(
            new SkillSource(new SkillPlace(scope, ".foundry/skills/" + name + "/SKILL.md"), SkillVersion.AtCommit(commit)),
            new SkillContent(new SkillHeading(name, "d"), "i"));
}
