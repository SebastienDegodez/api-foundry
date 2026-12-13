using Foundry.Application.Design;

namespace Foundry.UnitTest.Design;

/// <summary>The skill an AI call's journal names (§11 Audit, E4.1).</summary>
public sealed class AiCallSkillsTests
{
    private const string Commit = "a41f9c2e0d4b4a1c9f8e7d6c5b4a39281706f5e4";

    [Fact]
    public void ManySkillsAreCutWithinTheBoundNamingHowManyMore()
    {
        var skills = Ordered(
            Enumerable.Range(0, 20).Select(index => Skill("skill-" + index + "-" + new string('x', 40), Commit)));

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
        var skills = Ordered(
            Enumerable.Range(0, 7).Select(index => Skill((char)('a' + index) + new string('x', 63), ""))
                .Append(Skill("h" + new string('x', eighth - 1), ""))
                .Concat(Enumerable.Range(0, 2).Select(index => Skill((char)('i' + index) + new string('x', 63), ""))));

        var named = AiCallSkills.Of(skills);

        Assert.Equal(keptLength + ending.Length, named.Length);
        Assert.EndsWith(ending, named, StringComparison.Ordinal);
    }

    /// <summary>Six names of 64 characters and one of the given length, each cited with a commit.</summary>
    private static IReadOnlyList<AiSkill> SevenSkills(int last)
    {
        var skills = Enumerable.Range(0, 6)
            .Select(index => Skill((char)('a' + index) + new string('x', 63), Commit))
            .ToList();
        skills.Add(Skill("z" + new string('x', last - 1), Commit));
        return Ordered(skills);
    }

    /// <summary>The skills in the order the team space's files give them: by file, ordinal.</summary>
    private static IReadOnlyList<AiSkill> Ordered(IEnumerable<AiSkill> skills) =>
        [.. skills.OrderBy(skill => skill.Name, StringComparer.Ordinal)];

    /// <summary>A skill cited by the first seven characters of its commit, as the domain cites it; no citation without one.</summary>
    private static AiSkill Skill(string name, string commit) =>
        new(name, "d", "i", commit.Length == 0 ? name : name + "@" + commit[..7]);
}
