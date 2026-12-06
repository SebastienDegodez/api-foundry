using Foundry.Domain.TeamContext;

namespace Foundry.UnitTest.TeamContext;

/// <summary>
/// The skills and agents of a team space (E4.1): which file is refused and why, in which order they load, the bounds of
/// what the AI is sent and how a value cites a skill. Their reading from files is proven by the file-system adapter's
/// tests, their use in a generation by team-skills.feature. Port of TeamSkillsTest.java.
/// </summary>
public sealed class TeamSkillsTests
{
    private const string Commit = "a41f9c2e0d4b4a1c9f8e7d6c5b4a39281706f5e4";

    [Fact]
    public void AWellFormedSkillIsKeptWithWhatItSaysAndWhereItComesFrom()
    {
        var skills = TeamSkills.Loaded([
            Team("payments-iban-rules", "Payment references", "paymentReference: PAY-FR- then 8 digits", SkillVersion.AtCommit(Commit)),
        ]);

        var skill = skills.Skills[0];
        Assert.Equal(new SkillName("payments-iban-rules"), skill.Name);
        Assert.Equal("Payment references", skill.Description);
        Assert.Equal("paymentReference: PAY-FR- then 8 digits", skill.Instructions);
        Assert.Equal(new SkillPlace(SkillScope.Team, ".foundry/skills/payments-iban-rules/SKILL.md"), skill.Place);
        Assert.Equal(Commit, skill.Version.Commit);
        Assert.Equal("payments-iban-rules@a41f9c2", skill.Citation());
        Assert.Empty(skills.Refusals);
    }

    [Fact]
    public void ASkillOfAFolderThatIsNoCheckoutIsCitedByItsNameAlone() =>
        Assert.Equal("acme-contract-numbers", TeamSkills.Loaded([Company("acme-contract-numbers")]).Skills[0].Citation());

    [Fact]
    public void CompanySkillsComeFirstThenTheTeamsEachInTheOrderOfTheirFiles()
    {
        var skills = TeamSkills.Loaded([Team("zeta"), Team("alpha"), Company("omega"), Company("beta")]);

        Assert.Equal(["beta", "omega", "alpha", "zeta"], skills.Skills.Select(skill => skill.Name.Value));
    }

    [Fact]
    public void ASkillWithoutDescriptionIsRefusedNamingItsFileAndTheOthersAreKept()
    {
        var skills = TeamSkills.Loaded([
            Company("acme-contract-numbers"),
            Team("payments-iban-rules"),
            Reading(SkillScope.Team, ".foundry/skills/broken-skill/SKILL.md", "broken-skill", null, "Always broken values"),
        ]);

        Assert.Equal(
            [new SkillRefusal(new SkillPlace(SkillScope.Team, ".foundry/skills/broken-skill/SKILL.md"), SkillDefect.DescriptionMissing)],
            skills.Refusals);
        Assert.Equal(2, skills.Skills.Count);
        Assert.Equal("SkillDescriptionMissing", skills.Refusals[0].Defect.Reason);
    }

    [Theory]
    [InlineData(null, "A skill", "Do it", "SkillNameMissing")]
    [InlineData("  ", "A skill", "Do it", "SkillNameMissing")]
    [InlineData("Broken_Skill", "A skill", "Do it", "SkillNameInvalid")]
    [InlineData("other-skill", "A skill", "Do it", "SkillNameNotItsFile")]
    [InlineData("broken-skill", "   ", "Do it", "SkillDescriptionMissing")]
    [InlineData("broken-skill", "A skill", "  ", "SkillInstructionsMissing")]
    [InlineData("broken-skill", "A skill", "password: hunter2", "SkillHoldsSecret")]
    public void AReadingIsRefusedForItsFirstDefect(string? name, string description, string instructions, string reason)
    {
        var reading = Reading(SkillScope.Team, ".foundry/skills/broken-skill/SKILL.md", name, description, instructions);

        Assert.Equal(reason, reading.Defect()?.Reason);
    }

    [Fact]
    public void AnUnreadableFileIsRefusedBeforeAnythingElse()
    {
        var unreadable = SkillReading.Unreadable(Source(SkillScope.Team, ".foundry/skills/linked"));

        Assert.Equal(SkillDefect.FileNotReadable, unreadable.Defect());
        Assert.Equal(SkillDefect.FileNotReadable, TeamSkills.Loaded([unreadable]).Refusals[0].Defect);
    }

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

    // The screen reads these codes to say why a skill is refused, in the person's language
    [Fact]
    public void EachRefusalIsNamedByTheCodeTheScreenReads() =>
        Assert.Equal(
            ["SkillFileNotReadable", "SkillNameMissing", "SkillNameInvalid", "SkillNameNotItsFile", "SkillDescriptionMissing",
                "SkillDescriptionTooLong", "SkillInstructionsMissing", "SkillInstructionsTooLong", "SkillHoldsControlCharacter",
                "SkillHoldsSecret", "SkillNameTaken", "SkillsBeyondBound"],
            SkillDefect.All.Select(defect => defect.Reason));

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

    [Fact]
    public void ACitedNameIsOneOfTheSkillsOrNone()
    {
        var skills = TeamSkills.Loaded([Company("acme-contract-numbers")]);

        Assert.Equal("acme-contract-numbers", skills.Cited("acme-contract-numbers")!.Name.Value);
        Assert.Null(skills.Cited("invented-skill"));
        Assert.Null(TeamSkills.None().Cited("acme-contract-numbers"));
        Assert.Empty(TeamSkills.None().Skills);
        Assert.Empty(TeamSkills.None().Refusals);
    }

    [Theory]
    [InlineData("apiKey: sk-live-4242")]
    [InlineData("- token = abc")]
    [InlineData("\"password\": \"hunter2\"")]
    [InlineData("> client_secret: x")]
    [InlineData("* `x-api-key`: 123")]
    [InlineData("  pin=1234")]
    [InlineData("**apiKey**: sk-live-4242")]
    [InlineData("- **client secret**: x")]
    [InlineData("API key: sk-live-4242")]
    [InlineData("export GITHUB_TOKEN=ghp_4242")]
    [InlineData("| token | abc |")]
    [InlineData("| **Password** | hunter2 |")]
    [InlineData("__token__: x")]
    [InlineData("| password | a:b |")]
    [InlineData("password\t:x")]
    [InlineData("token := x")]
    [InlineData("1. password: x")]
    public void ALineGivingAValueToACredentialNameHoldsASecret(string line) =>
        Assert.True(Content("Rules\n" + line + "\nmore").HoldsSecret(), line);

    [Theory]
    [InlineData("contractNumber: CT-2026-000123")]
    [InlineData("Never write a password.")]
    [InlineData("token:")]
    [InlineData("options: many")]
    [InlineData("shipping: express")]
    [InlineData("Password:\nany fictitious value")]
    [InlineData("token =\n  abc")]
    [InlineData("| token |  |")]
    [InlineData("| field | rule |\n|---|---|\n| iban | FR76 then 23 digits |")]
    [InlineData("Never write a real password: invent one")]
    public void ALineWithoutValueOrWithoutCredentialNameHoldsNone(string line) =>
        Assert.False(Content(line).HoldsSecret(), line);

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    public async Task AnyLineOfTheLongestInstructionsIsReadInLinearTime(int shape)
    {
        string[] lines =
        [
            new string('_', 6000), "| " + new string(' ', 5998), string.Concat(Enumerable.Repeat("* ", 3000)),
            string.Concat(Enumerable.Repeat("a ", 3000)), new string('-', 6000),
            "|" + string.Concat(Enumerable.Repeat("x ", 2999)) + "|", new string('"', 5990) + "token: x",
        ];
        var line = lines[shape - 1];
        // Like Java's assertTimeoutPreemptively: a runaway match fails the test instead of hanging the suite.
        // WaitAsync throws a TimeoutException past one second.
        var holds = await Task.Run(() => Content(line).HoldsSecret(), TestContext.Current.CancellationToken)
            .WaitAsync(TimeSpan.FromSeconds(1), TestContext.Current.CancellationToken);

        Assert.False(holds, line[..20]);
    }

    [Fact]
    public void AKeyIsLookedForOnlyInTheCharactersBeforeTheBound()
    {
        Assert.True(Content(new string('p', SkillLine.LongestKey - 8) + "password: x").HoldsSecret());
        Assert.False(Content(new string('p', SkillLine.LongestKey - 7) + "password: x").HoldsSecret());
    }

    [Theory]
    [InlineData("apiKey: sk-live-4242")]
    [InlineData("Payments.\nAPI key: sk-4242")]
    public void ADescriptionGivingAValueToACredentialNameHoldsASecretToo(string description)
    {
        var reading = new SkillReading(
            Source(SkillScope.Team, ".foundry/skills/leaky/SKILL.md"),
            new SkillContent(new SkillHeading("leaky", description), "Rules"));

        Assert.Equal(SkillDefect.HoldsSecret, reading.Defect());
    }

    [Theory]
    [InlineData("Rules\u0000")]
    [InlineData("Ru\u001bles")]
    [InlineData("Rules\rmore")]
    [InlineData("Rules\u007f")]
    public void ASkillHoldingAControlCharacterIsRefused(string instructions)
    {
        Assert.Equal(SkillDefect.HoldsControlCharacter, Team("odd", "A skill", instructions, SkillVersion.None()).Defect());
        Assert.Equal(SkillDefect.HoldsControlCharacter, Team("odd", "A\u0000skill", "Rules", SkillVersion.None()).Defect());
    }

    [Fact]
    public void ALineFeedOrATabIsNoControlCharacterOfASkill() =>
        Assert.Null(Team("tidy", "A\tskill", "Rules\n\tindented", SkillVersion.None()).Defect());

    [Fact]
    public void ContentInstructionsAreTrimmed() => Assert.Equal("Do it", Content("\n  Do it \n").Instructions);

    [Theory]
    [InlineData("payments-iban-rules")]
    [InlineData("a")]
    [InlineData("a1-b2")]
    public void ASkillNameIsLowerCaseWordsJoinedByHyphens(string name) =>
        Assert.Equal(new SkillName(name), SkillName.Named(name));

    [Theory]
    [InlineData("Payments")]
    [InlineData("-a")]
    [InlineData("a-")]
    [InlineData("a--b")]
    [InlineData("a_b")]
    [InlineData("a b")]
    [InlineData("")]
    public void AnyOtherTextIsNoSkillName(string name)
    {
        Assert.Null(SkillName.Named(name));
        Assert.Throws<ArgumentException>(() => new SkillName(name));
    }

    [Fact]
    public void ASkillNameHasAtMostSixtyFourCharacters()
    {
        Assert.NotNull(SkillName.Named(new string('a', 64)));
        Assert.Null(SkillName.Named(new string('a', 65)));
        Assert.Null(SkillName.Named(null));
    }

    [Theory]
    [InlineData(".foundry/skills/payments-iban-rules/SKILL.md", SkillKind.Skill, "payments-iban-rules")]
    [InlineData(".foundry/skills/reviewer.agent.md", SkillKind.Agent, "reviewer")]
    [InlineData("SKILL.md", SkillKind.Agent, null)]
    public void APlaceTellsItsKindAndTheNameItsFileGives(string file, SkillKind kind, string? name)
    {
        var place = new SkillPlace(SkillScope.Team, file);

        Assert.Equal(kind, place.Kind());
        Assert.Equal(name, place.NameOfItsFile());
    }

    [Fact]
    public void ASkillFolderAtTheRootIsNamedByItsFolder() =>
        Assert.Equal("rules", new SkillPlace(SkillScope.Company, "rules/SKILL.md").NameOfItsFile());

    [Theory]
    [InlineData("a41f9c2")]
    [InlineData("A41F9C2E0D4B4A1C9F8E7D6C5B4A39281706F5E4")]
    [InlineData("ref: refs/heads/main")]
    [InlineData("a41f9c2e0d4b4a1c9f8e7d6c5b4a39281706f5e")]
    public void AVersionIsTheNameOfACommitOrNone(string text)
    {
        Assert.Equal(SkillVersion.None(), SkillVersion.AtCommit(text));
        Assert.Null(SkillVersion.AtCommit(text).Cited());
    }

    [Fact]
    public void AVersionIsCitedByTheFirstSevenCharactersOfItsCommit()
    {
        Assert.Equal("a41f9c2", SkillVersion.AtCommit(Commit).Cited());
        Assert.Equal("0123456", SkillVersion.AtCommit(string.Concat(Enumerable.Repeat("0123456789", 6)) + "abcd").Cited());
        Assert.Equal(SkillVersion.None(), SkillVersion.AtCommit(null));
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
