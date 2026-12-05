package io.github.qa.foundry.infrastructure.skills;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.SkillDefect;
import io.github.qa.foundry.domain.teamcontext.SkillKind;
import io.github.qa.foundry.domain.teamcontext.SkillReading;
import io.github.qa.foundry.domain.teamcontext.SkillRefusal;
import io.github.qa.foundry.domain.teamcontext.SkillScope;
import io.github.qa.foundry.domain.teamcontext.SkillVersion;
import io.github.qa.foundry.domain.teamcontext.TeamSkill;
import io.github.qa.foundry.domain.teamcontext.TeamSkills;
import java.io.IOException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.List;
import java.util.Optional;
import java.util.stream.IntStream;
import java.util.stream.Stream;
import org.junit.jupiter.api.BeforeEach;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.io.TempDir;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.ValueSource;

/**
 * The skills and agents of the company and of a team space read from the team
 * spaces directory (E4.1, §11 Isolation): the reference skills of
 * {@code reference/team-skills/} copied under a temporary directory, the
 * company's as the directory's own {@code .foundry/skills/}, each folder made a
 * git checkout or not by the test. Team files are untrusted: links, sizes,
 * encodings, front matters and refs are each refused without an exception.
 */
class FileSystemTeamSkillsTest {
   private static final Path REFERENCE = Path.of("src/test/resources/reference/team-skills");
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");
   private static final String COMMIT = "a41f9c2e0d4b4a1c9f8e7d6c5b4a39281706f5e4";
   private static final String OTHER_COMMIT = "0b1c2d3e4f5a69788796a5b4c3d2e1f00a1b2c3d";

   @TempDir
   Path directory;

   private FileSystemTeamSkills files;

   @BeforeEach
   void copyTheReferenceSkills() throws IOException {
      copy(REFERENCE.resolve("company"), directory);
      copy(REFERENCE.resolve("payments-team"), directory.resolve("payments-team"));
      copy(REFERENCE.resolve("claims-team"), directory.resolve("claims-team"));
      files = new FileSystemTeamSkills(directory);
   }

   @Test
   void theCompanySkillsThenTheTeamsAreReadAndTheMalformedOneIsRefusedNamingItsFile() {
      TeamSkills skills = TeamSkills.loaded(files.skillsOf(PAYMENTS));

      assertEquals(List.of("acme-contract-numbers", "payments-iban-rules", "reviewer"),
            skills.skills().stream().map(skill -> skill.name().value()).toList());
      TeamSkill company = skills.skills().getFirst();
      assertEquals(SkillScope.COMPANY, company.place().scope());
      assertEquals(".foundry/skills/acme-contract-numbers/SKILL.md", company.place().file());
      assertEquals("Contract numbers in the house format", company.description());
      assertEquals("# Contract numbers\n\nEvery `contractNumber` is `CT-`, the year, `-`, then six digits: "
            + "`CT-2026-000123`.", company.instructions());
      assertEquals(List.of(new SkillRefusal(new io.github.qa.foundry.domain.teamcontext.SkillPlace(SkillScope.TEAM,
            ".foundry/skills/broken-skill/SKILL.md"), SkillDefect.DESCRIPTION_MISSING)), skills.refusals());
   }

   @Test
   void anAgentBringsItsInstructionsAndNeverItsToolsNorItsModel() {
      TeamSkill agent = TeamSkills.loaded(files.skillsOf(PAYMENTS)).cited("reviewer").orElseThrow();

      assertEquals(SkillKind.AGENT, agent.place().kind());
      assertEquals(".foundry/skills/reviewer.agent.md", agent.place().file());
      assertEquals("Prefer values a payments clerk would recognise.", agent.instructions());
   }

   @Test
   void aTeamSpaceNeverReadsTheSkillsOfAnotherTeamSpace() {
      assertEquals(List.of("acme-contract-numbers", "claims-only"),
            TeamSkills.loaded(files.skillsOf(new TeamSpaceId("claims-team"))).skills().stream()
                  .map(skill -> skill.name().value()).toList());
      assertTrue(
            files.skillsOf(PAYMENTS).stream().noneMatch(reading -> reading.source().place().file().contains("claims")));
   }

   @Test
   void aTeamSpaceWithoutFolderReadsTheCompanySkillsAlone() {
      assertEquals(List.of(".foundry/skills/acme-contract-numbers/SKILL.md"), files(new TeamSpaceId("new-team")));
      assertEquals(List.of(), new FileSystemTeamSkills(directory.resolve("nowhere")).skillsOf(PAYMENTS));
   }

   @Test
   void eachSkillCarriesTheCommitItsCheckoutIsAtThroughItsBranch() throws IOException {
      checkout(directory.resolve("payments-team"), "ref: refs/heads/main\n");
      write(directory.resolve("payments-team/.git/refs/heads/main"), COMMIT + "\n");

      assertEquals(Optional.of(COMMIT), version("payments-iban-rules").commit());
      assertEquals(SkillVersion.none(), version("acme-contract-numbers"));
   }

   @Test
   void aBranchPackedByGitAndADetachedHeadGiveTheirCommit() throws IOException {
      checkout(directory, "ref: refs/heads/main\n");
      write(directory.resolve(".git/packed-refs"), "# pack-refs with: peeled fully-peeled sorted\n" + OTHER_COMMIT
            + " refs/heads/other\n" + COMMIT + " refs/heads/main\n");
      checkout(directory.resolve("payments-team"), OTHER_COMMIT + "\n");

      assertEquals(Optional.of(COMMIT), version("acme-contract-numbers").commit());
      assertEquals(Optional.of(OTHER_COMMIT), version("payments-iban-rules").commit());
   }

   @ParameterizedTest
   @ValueSource(strings = {"ref: refs/../../../etc/passwd", "ref: refs/heads/../../config", "ref: heads/main",
         "ref: refs/heads/missing", "not a commit", "ref: refs//heads"})
   void aHeadThatNamesNoCommitOrLeavesGitGivesNone(String head) throws IOException {
      checkout(directory.resolve("payments-team"), head + "\n");
      write(directory.resolve("payments-team/.git/config"), COMMIT + "\n");

      assertEquals(SkillVersion.none(), version("payments-iban-rules"));
   }

   @Test
   void aLinkedWorktreeOrALinkedHeadGivesNoCommit() throws IOException {
      write(directory.resolve("payments-team/.git"), "gitdir: /elsewhere\n");
      Path outside = Files.writeString(directory.resolve("head-elsewhere"), COMMIT + "\n");
      checkout(directory, "unused");
      Files.delete(directory.resolve(".git/HEAD"));
      Files.createSymbolicLink(directory.resolve(".git/HEAD"), outside);

      assertEquals(SkillVersion.none(), version("payments-iban-rules"));
      assertEquals(SkillVersion.none(), version("acme-contract-numbers"));
   }

   @Test
   void aRefFolderLinkedOutsideGitGivesNoCommit() throws IOException {
      checkout(directory.resolve("payments-team"), "ref: refs/heads/main\n");
      Path outside = Files.createDirectories(directory.resolve("outside-heads"));
      write(outside.resolve("main"), COMMIT + "\n");
      Files.createSymbolicLink(directory.resolve("payments-team/.git/refs/heads"), outside);

      assertEquals(SkillVersion.none(), version("payments-iban-rules"));
   }

   @Test
   void aSkillFolderOrAFileLinkedElsewhereIsRefusedUnread() throws IOException {
      Path skills = directory.resolve("payments-team/.foundry/skills");
      Files.createSymbolicLink(skills.resolve("claims-copy"),
            directory.resolve("claims-team/.foundry/skills/claims-only"));
      Files.createDirectories(skills.resolve("linked-file"));
      Files.createSymbolicLink(skills.resolve("linked-file/SKILL.md"),
            directory.resolve("claims-team/.foundry/skills/claims-only/SKILL.md"));
      Files.createSymbolicLink(skills.resolve("linked.agent.md"), skills.resolve("reviewer.agent.md"));

      List<SkillReading> readings = files.skillsOf(PAYMENTS);

      assertEquals(
            List.of(".foundry/skills/claims-copy", ".foundry/skills/linked-file/SKILL.md",
                  ".foundry/skills/linked.agent.md"),
            readings.stream().filter(reading -> reading.content().isEmpty())
                  .map(reading -> reading.source().place().file()).toList());
   }

   @Test
   void aSkillsFolderLinkedOutsideItsTeamSpaceIsNotRead() throws IOException {
      Path team = Files.createDirectories(directory.resolve("linked-team/.foundry"));
      Files.createSymbolicLink(team.resolve("skills"), directory.resolve("claims-team/.foundry/skills"));

      assertEquals(List.of(".foundry/skills/acme-contract-numbers/SKILL.md"), files(new TeamSpaceId("linked-team")));
   }

   @Test
   void aFileBeyondSixtyFourKibibytesOrNotUtf8IsNotReadable() throws IOException {
      Path skills = directory.resolve("payments-team/.foundry/skills");
      write(skills.resolve("huge/SKILL.md"), "---\nname: huge\ndescription: Huge\n---\n" + "x".repeat(64 * 1024));
      Files.createDirectories(skills.resolve("latin"));
      Files.write(skills.resolve("latin/SKILL.md"),
            "---\nname: latin\ndescription: Déjà\n---\nRègles".getBytes(StandardCharsets.ISO_8859_1));

      assertEquals(List.of(SkillDefect.FILE_NOT_READABLE, SkillDefect.FILE_NOT_READABLE),
            TeamSkills.loaded(files.skillsOf(PAYMENTS)).refusals().stream()
                  .filter(
                        refusal -> refusal.place().file().contains("huge") || refusal.place().file().contains("latin"))
                  .map(SkillRefusal::defect).toList());
   }

   @ParameterizedTest
   @ValueSource(strings = {"name: plain\ndescription: No marker\n\nDo it",
         "---\nname: plain\ndescription: Never closed\nDo it", "---\n- a list\n- not a mapping\n---\nDo it",
         "---\nname: [unclosed\n---\nDo it", "---\nname: plain\nname: twice\ndescription: Duplicate keys\n---\nDo it",
         "---\na: &a [x, x, x, x, x, x, x, x, x, x]\nb: &b [*a, *a, *a, *a, *a, *a, *a, *a, *a, *a]\nc: [*b, *b, *b, *b, *b, *b, *b, *b, *b, *b]\nname: plain\ndescription: Aliases\n---\nDo it",
         "---\nname: plain\ndescription: Glued\n---Do it"})
   void aFileWhoseFrontMatterIsMissingOrNotOneBoundedMappingIsNotReadable(String text) {
      assertEquals(Optional.empty(), SkillFileText.content(text));
   }

   @Test
   void aFrontMatterBeyondFourKibibytesIsNotRead() {
      assertEquals(Optional.empty(),
            SkillFileText.content("---\nname: plain\ndescription: " + "d".repeat(4096) + "\n---\nDo it"));
   }

   @Test
   void aFrontMatterIsReadWithWindowsLineEndingsAByteOrderMarkAndNonTextValues() {
      var content = SkillFileText.content("﻿---\r\nname: plain\r\ndescription: 42\r\n---\r\nDo it\r\n").orElseThrow();

      assertEquals(Optional.of("plain"), content.heading().name());
      assertEquals(Optional.empty(), content.heading().description());
      assertEquals("Do it", content.instructions());
      assertEquals(Optional.of(""),
            SkillFileText.content("---\nname: plain\ndescription: d\n---").map(text -> text.instructions()));
   }

   @Test
   void aBomOfAliasesInTheFrontMatterIsRefusedNotExpanded() {
      String bomb = "---\n"
            + IntStream.range(0, 12).mapToObj(index -> "a" + index + ": &a" + index + " [x]\n").reduce("",
                  String::concat)
            + "b: ["
            + IntStream.range(0, 12).mapToObj(index -> "*a" + index).reduce((a, b) -> a + ", " + b).orElseThrow()
            + "]\nname: plain\ndescription: d\n---\nDo it";

      assertEquals(Optional.empty(), SkillFileText.content(bomb));
   }

   @Test
   void onlyTheFirstSixtyFourEntriesOfASkillsFolderAreLookedAt() throws IOException {
      Path skills = directory.resolve("payments-team/.foundry/skills");
      for (int index = 0; index < 70; index++) {
         write(skills.resolve("bulk-%02d/SKILL.md".formatted(index)),
               "---\nname: bulk-%02d\ndescription: Bulk\n---\nDo it".formatted(index));
      }

      List<String> team = files(PAYMENTS).stream().filter(file -> !file.contains("acme")).toList();

      // README.md and assets/ come first in name order and are no skill.
      assertEquals(FileSystemTeamSkills.MOST_ENTRIES - 2, team.size(), team.toString());
      assertTrue(team.contains(".foundry/skills/bulk-60/SKILL.md"), team.toString());
      assertTrue(!team.contains(".foundry/skills/bulk-61/SKILL.md"), team.toString());
   }

   private List<String> files(TeamSpaceId teamSpaceId) {
      return files.skillsOf(teamSpaceId).stream().map(reading -> reading.source().place().file()).toList();
   }

   private SkillVersion version(String name) {
      return TeamSkills.loaded(files.skillsOf(PAYMENTS)).cited(name).orElseThrow().version();
   }

   private static void checkout(Path folder, String head) throws IOException {
      Files.createDirectories(folder.resolve(".git/refs"));
      Files.writeString(folder.resolve(".git/HEAD"), head);
   }

   private static void write(Path file, String text) throws IOException {
      Files.createDirectories(file.getParent());
      Files.writeString(file, text);
   }

   private static void copy(Path from, Path to) throws IOException {
      try (Stream<Path> paths = Files.walk(from)) {
         for (Path path : paths.toList()) {
            Path target = to.resolve(from.relativize(path).toString());
            if (Files.isDirectory(path)) {
               Files.createDirectories(target);
            } else {
               Files.copy(path, target);
            }
         }
      }
   }
}
