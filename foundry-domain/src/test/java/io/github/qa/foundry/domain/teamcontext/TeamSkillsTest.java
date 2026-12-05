package io.github.qa.foundry.domain.teamcontext;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTimeoutPreemptively;
import static org.junit.jupiter.api.Assertions.assertTrue;

import java.time.Duration;
import java.util.List;
import java.util.Optional;
import java.util.stream.IntStream;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;
import org.junit.jupiter.params.provider.ValueSource;

/**
 * The skills and agents of a team space (E4.1): which file is refused and why,
 * in which order they load, the bounds of what the AI is sent and how a value
 * cites a skill. Their reading from files is proven by
 * FileSystemTeamSkillsTest, their use in a generation by team-skills.feature.
 */
class TeamSkillsTest {
   private static final String COMMIT = "a41f9c2e0d4b4a1c9f8e7d6c5b4a39281706f5e4";

   @Test
   void aWellFormedSkillIsKeptWithWhatItSaysAndWhereItComesFrom() {
      TeamSkills skills = TeamSkills.loaded(List.of(team("payments-iban-rules", "Payment references",
            "paymentReference: PAY-FR- then 8 digits", SkillVersion.atCommit(COMMIT))));

      TeamSkill skill = skills.skills().getFirst();
      assertEquals(new SkillName("payments-iban-rules"), skill.name());
      assertEquals("Payment references", skill.description());
      assertEquals("paymentReference: PAY-FR- then 8 digits", skill.instructions());
      assertEquals(new SkillPlace(SkillScope.TEAM, ".foundry/skills/payments-iban-rules/SKILL.md"), skill.place());
      assertEquals(Optional.of(COMMIT), skill.version().commit());
      assertEquals("payments-iban-rules@a41f9c2", skill.citation());
      assertEquals(List.of(), skills.refusals());
   }

   @Test
   void aSkillOfAFolderThatIsNoCheckoutIsCitedByItsNameAlone() {
      assertEquals("acme-contract-numbers",
            TeamSkills.loaded(List.of(company("acme-contract-numbers"))).skills().getFirst().citation());
   }

   @Test
   void companySkillsComeFirstThenTheTeamsEachInTheOrderOfTheirFiles() {
      TeamSkills skills = TeamSkills.loaded(List.of(team("zeta"), team("alpha"), company("omega"), company("beta")));

      assertEquals(List.of("beta", "omega", "alpha", "zeta"),
            skills.skills().stream().map(skill -> skill.name().value()).toList());
   }

   @Test
   void aSkillWithoutDescriptionIsRefusedNamingItsFileAndTheOthersAreKept() {
      TeamSkills skills = TeamSkills.loaded(List.of(company("acme-contract-numbers"), team("payments-iban-rules"),
            reading(SkillScope.TEAM, ".foundry/skills/broken-skill/SKILL.md", Optional.of("broken-skill"),
                  Optional.empty(), "Always broken values")));

      assertEquals(List.of(new SkillRefusal(new SkillPlace(SkillScope.TEAM, ".foundry/skills/broken-skill/SKILL.md"),
            SkillDefect.DESCRIPTION_MISSING)), skills.refusals());
      assertEquals(2, skills.skills().size());
      assertEquals("SkillDescriptionMissing", skills.refusals().getFirst().defect().reason());
   }

   @ParameterizedTest
   @CsvSource(delimiter = '|', nullValues = "NULL", value = {"NULL|A skill|Do it|NAME_MISSING",
         "'  '|A skill|Do it|NAME_MISSING", "Broken_Skill|A skill|Do it|NAME_INVALID",
         "other-skill|A skill|Do it|NAME_NOT_ITS_FILE", "broken-skill|'   '|Do it|DESCRIPTION_MISSING",
         "broken-skill|A skill|'  '|INSTRUCTIONS_MISSING", "broken-skill|A skill|password: hunter2|HOLDS_SECRET"})
   void aReadingIsRefusedForItsFirstDefect(String name, String description, String instructions, SkillDefect defect) {
      SkillReading reading = reading(SkillScope.TEAM, ".foundry/skills/broken-skill/SKILL.md",
            Optional.ofNullable(name), Optional.of(description), instructions);

      assertEquals(Optional.of(defect), reading.defect());
   }

   @Test
   void anUnreadableFileIsRefusedBeforeAnythingElse() {
      SkillReading unreadable = SkillReading.unreadable(source(SkillScope.TEAM, ".foundry/skills/linked"));

      assertEquals(Optional.of(SkillDefect.FILE_NOT_READABLE), unreadable.defect());
      assertEquals(SkillDefect.FILE_NOT_READABLE,
            TeamSkills.loaded(List.of(unreadable)).refusals().getFirst().defect());
   }

   @Test
   void aDescriptionOrInstructionsBeyondTheirBoundAreRefused() {
      assertEquals(Optional.of(SkillDefect.DESCRIPTION_TOO_LONG), reading(SkillScope.TEAM,
            ".foundry/skills/long/SKILL.md", Optional.of("long"), Optional.of("d".repeat(1025)), "Do it").defect());
      assertEquals(Optional.empty(), reading(SkillScope.TEAM, ".foundry/skills/long/SKILL.md", Optional.of("long"),
            Optional.of("d".repeat(1024)), "i".repeat(6000)).defect());
      assertEquals(Optional.of(SkillDefect.INSTRUCTIONS_TOO_LONG), reading(SkillScope.TEAM,
            ".foundry/skills/long/SKILL.md", Optional.of("long"), Optional.of("A skill"), "i".repeat(6001)).defect());
   }

   @Test
   void anAgentCarriesTheNameOfItsFile() {
      SkillReading agent = reading(SkillScope.TEAM, ".foundry/skills/reviewer.agent.md", Optional.of("reviewer"),
            Optional.of("Reviews values"), "Prefer realistic values");

      assertEquals(Optional.empty(), agent.defect());
      assertEquals(SkillKind.AGENT, agent.source().place().kind());
      assertEquals(Optional.of(SkillDefect.NAME_NOT_ITS_FILE),
            reading(SkillScope.TEAM, ".foundry/skills/reviewer.agent.md", Optional.of("other"),
                  Optional.of("Reviews values"), "Prefer realistic values").defect());
   }

   @Test
   void aTeamCannotReplaceACompanySkillNorTwoSkillsShareAName() {
      TeamSkills skills = TeamSkills.loaded(
            List.of(company("pii-safe-names"), reading(SkillScope.TEAM, ".foundry/skills/pii-safe-names.agent.md",
                  Optional.of("pii-safe-names"), Optional.of("Real names please"), "Use real names")));

      assertEquals(List.of("pii-safe-names"), skills.skills().stream().map(skill -> skill.name().value()).toList());
      assertEquals(SkillScope.COMPANY, skills.skills().getFirst().place().scope());
      assertEquals(List.of(SkillDefect.NAME_TAKEN), skills.refusals().stream().map(SkillRefusal::defect).toList());
   }

   @Test
   void atMostTwentySkillsAreKept() {
      TeamSkills skills = TeamSkills
            .loaded(IntStream.rangeClosed(1, 21).mapToObj(index -> team("skill-%02d".formatted(index))).toList());

      assertEquals(20, skills.skills().size());
      assertEquals(List.of(new SkillRefusal(new SkillPlace(SkillScope.TEAM, ".foundry/skills/skill-21/SKILL.md"),
            SkillDefect.BEYOND_BOUND)), skills.refusals());
   }

   @Test
   void atMostTwelveThousandCharactersOfNamesDescriptionsAndInstructionsAreKeptAllTogether() {
      // first 5 + 1 + 6000, fourth 6 + 1 + 1, second 6 + 1 + 5979: 12,000 exactly.
      TeamSkills skills = TeamSkills.loaded(List.of(team("first", "A", "a".repeat(6000), SkillVersion.none()),
            team("second", "B", "b".repeat(5979), SkillVersion.none()), team("third", "C", "c", SkillVersion.none()),
            team("fourth", "D", "d", SkillVersion.none())));

      assertEquals(List.of("first", "fourth", "second"),
            skills.skills().stream().map(skill -> skill.name().value()).toList());
      assertEquals(List.of(".foundry/skills/third/SKILL.md"),
            skills.refusals().stream().map(refusal -> refusal.place().file()).toList());
   }

   @Test
   void longDescriptionsCountTowardsTheBoundSoThatAllThatIsKeptIsSent() {
      // each skill-NN: 8 + 1000 + 1 = 1009 characters, eleven of them 11,099.
      TeamSkills skills = TeamSkills.loaded(IntStream.rangeClosed(1, 20)
            .mapToObj(index -> team("skill-%02d".formatted(index), "d".repeat(1000), "i", SkillVersion.none()))
            .toList());

      assertEquals(11, skills.skills().size());
      assertEquals(9, skills.refusals().size());
      assertTrue(skills.refusals().stream().allMatch(refusal -> refusal.defect() == SkillDefect.BEYOND_BOUND));
      assertEquals(Optional.empty(), skills.cited("skill-12"));
   }

   @Test
   void aCitedNameIsOneOfTheSkillsOrNone() {
      TeamSkills skills = TeamSkills.loaded(List.of(company("acme-contract-numbers")));

      assertEquals("acme-contract-numbers", skills.cited("acme-contract-numbers").orElseThrow().name().value());
      assertEquals(Optional.empty(), skills.cited("invented-skill"));
      assertEquals(Optional.empty(), TeamSkills.none().cited("acme-contract-numbers"));
      assertTrue(TeamSkills.none().skills().isEmpty());
      assertTrue(TeamSkills.none().refusals().isEmpty());
   }

   @ParameterizedTest
   @ValueSource(strings = {"apiKey: sk-live-4242", "- token = abc", "\"password\": \"hunter2\"", "> client_secret: x",
         "* `x-api-key`: 123", "  pin=1234", "**apiKey**: sk-live-4242", "- **client secret**: x",
         "API key: sk-live-4242", "export GITHUB_TOKEN=ghp_4242", "| token | abc |", "| **Password** | hunter2 |",
         "__token__: x", "| password | a:b |", "password\t:x", "token := x", "1. password: x"})
   void aLineGivingAValueToACredentialNameHoldsASecret(String line) {
      assertTrue(content("Rules\n" + line + "\nmore").holdsSecret(), line);
   }

   @ParameterizedTest
   @ValueSource(strings = {"contractNumber: CT-2026-000123", "Never write a password.", "token:", "options: many",
         "shipping: express", "Password:\nany fictitious value", "token =\n  abc", "| token |  |",
         "| field | rule |\n|---|---|\n| iban | FR76 then 23 digits |", "Never write a real password: invent one"})
   void aLineWithoutValueOrWithoutCredentialNameHoldsNone(String line) {
      assertFalse(content(line).holdsSecret(), line);
   }

   @ParameterizedTest
   @ValueSource(ints = {1, 2, 3, 4, 5, 6, 7})
   void anyLineOfTheLongestInstructionsIsReadInLinearTime(int shape) {
      String line = List.of("_".repeat(6000), "| " + " ".repeat(5998), "* ".repeat(3000), "a ".repeat(3000),
            "-".repeat(6000), "|" + "x ".repeat(2999) + "|", "\"".repeat(5990) + "token: x").get(shape - 1);

      boolean holds = assertTimeoutPreemptively(Duration.ofMillis(100), () -> content(line).holdsSecret());

      assertFalse(holds, line.substring(0, 20));
   }

   @Test
   void aKeyIsLookedForOnlyInTheCharactersBeforeTheBound() {
      assertTrue(content("p".repeat(SkillLine.LONGEST_KEY - 8) + "password: x").holdsSecret());
      assertFalse(content("p".repeat(SkillLine.LONGEST_KEY - 7) + "password: x").holdsSecret());
   }

   @ParameterizedTest
   @ValueSource(strings = {"apiKey: sk-live-4242", "Payments.\nAPI key: sk-4242"})
   void aDescriptionGivingAValueToACredentialNameHoldsASecretToo(String description) {
      SkillReading reading = new SkillReading(source(SkillScope.TEAM, ".foundry/skills/leaky/SKILL.md"),
            Optional.of(new SkillContent(new SkillHeading(Optional.of("leaky"), Optional.of(description)), "Rules")));

      assertEquals(Optional.of(SkillDefect.HOLDS_SECRET), reading.defect());
   }

   @ParameterizedTest
   @ValueSource(strings = {"Rules\u0000", "Ru\u001bles", "Rules\rmore", "Rules\u007f"})
   void aSkillHoldingAControlCharacterIsRefused(String instructions) {
      assertEquals(Optional.of(SkillDefect.HOLDS_CONTROL_CHARACTER),
            team("odd", "A skill", instructions, SkillVersion.none()).defect());
      assertEquals(Optional.of(SkillDefect.HOLDS_CONTROL_CHARACTER),
            team("odd", "A\u0000skill", "Rules", SkillVersion.none()).defect());
   }

   @Test
   void aLineFeedOrATabIsNoControlCharacterOfASkill() {
      assertEquals(Optional.empty(), team("tidy", "A\tskill", "Rules\n\tindented", SkillVersion.none()).defect());
   }

   @Test
   void contentInstructionsAreTrimmed() {
      assertEquals("Do it", content("\n  Do it \n").instructions());
   }

   @ParameterizedTest
   @ValueSource(strings = {"payments-iban-rules", "a", "a1-b2"})
   void aSkillNameIsLowerCaseWordsJoinedByHyphens(String name) {
      assertEquals(Optional.of(new SkillName(name)), SkillName.named(name));
   }

   @ParameterizedTest
   @ValueSource(strings = {"Payments", "-a", "a-", "a--b", "a_b", "a b", ""})
   void anyOtherTextIsNoSkillName(String name) {
      assertEquals(Optional.empty(), SkillName.named(name));
      assertThrows(IllegalArgumentException.class, () -> new SkillName(name));
   }

   @Test
   void aSkillNameHasAtMostSixtyFourCharacters() {
      assertTrue(SkillName.named("a".repeat(64)).isPresent());
      assertEquals(Optional.empty(), SkillName.named("a".repeat(65)));
      assertEquals(Optional.empty(), SkillName.named(null));
   }

   @ParameterizedTest
   @CsvSource({".foundry/skills/payments-iban-rules/SKILL.md,SKILL,payments-iban-rules",
         ".foundry/skills/reviewer.agent.md,AGENT,reviewer", "SKILL.md,AGENT,"})
   void aPlaceTellsItsKindAndTheNameItsFileGives(String file, SkillKind kind, String name) {
      SkillPlace place = new SkillPlace(SkillScope.TEAM, file);

      assertEquals(kind, place.kind());
      assertEquals(Optional.ofNullable(name), place.nameOfItsFile());
   }

   @Test
   void aSkillFolderAtTheRootIsNamedByItsFolder() {
      assertEquals(Optional.of("rules"), new SkillPlace(SkillScope.COMPANY, "rules/SKILL.md").nameOfItsFile());
   }

   @ParameterizedTest
   @ValueSource(strings = {"a41f9c2", "A41F9C2E0D4B4A1C9F8E7D6C5B4A39281706F5E4", "ref: refs/heads/main",
         "a41f9c2e0d4b4a1c9f8e7d6c5b4a39281706f5e"})
   void aVersionIsTheNameOfACommitOrNone(String text) {
      assertEquals(SkillVersion.none(), SkillVersion.atCommit(text));
      assertEquals(Optional.empty(), SkillVersion.atCommit(text).cited());
   }

   @Test
   void aVersionIsCitedByTheFirstSevenCharactersOfItsCommit() {
      assertEquals(Optional.of("a41f9c2"), SkillVersion.atCommit(COMMIT).cited());
      assertEquals(Optional.of("0123456"), SkillVersion.atCommit("0123456789".repeat(6) + "abcd").cited());
      assertEquals(SkillVersion.none(), SkillVersion.atCommit(null));
   }

   private static SkillContent content(String instructions) {
      return new SkillContent(new SkillHeading(Optional.of("x"), Optional.of("y")), instructions);
   }

   private static SkillReading company(String name) {
      return reading(SkillScope.COMPANY, ".foundry/skills/" + name + "/SKILL.md", Optional.of(name),
            Optional.of("A company skill"), "Rules of the company");
   }

   private static SkillReading team(String name) {
      return team(name, "A team skill", "Rules of the team", SkillVersion.none());
   }

   private static SkillReading team(String name, String description, String instructions, SkillVersion version) {
      return new SkillReading(
            new SkillSource(new SkillPlace(SkillScope.TEAM, ".foundry/skills/" + name + "/SKILL.md"), version),
            Optional.of(new SkillContent(new SkillHeading(Optional.of(name), Optional.of(description)), instructions)));
   }

   private static SkillReading reading(SkillScope scope, String file, Optional<String> name,
         Optional<String> description, String instructions) {
      return new SkillReading(source(scope, file),
            Optional.of(new SkillContent(new SkillHeading(name, description), instructions)));
   }

   private static SkillSource source(SkillScope scope, String file) {
      return new SkillSource(new SkillPlace(scope, file), SkillVersion.none());
   }
}
