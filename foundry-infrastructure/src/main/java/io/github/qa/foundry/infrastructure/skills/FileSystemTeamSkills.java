package io.github.qa.foundry.infrastructure.skills;

import io.github.qa.foundry.application.teamcontext.port.TeamSkillFiles;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.SkillPlace;
import io.github.qa.foundry.domain.teamcontext.SkillReading;
import io.github.qa.foundry.domain.teamcontext.SkillScope;
import io.github.qa.foundry.domain.teamcontext.SkillSource;
import io.github.qa.foundry.domain.teamcontext.SkillVersion;
import java.io.IOException;
import java.nio.file.Files;
import java.nio.file.LinkOption;
import java.nio.file.Path;
import java.util.List;
import java.util.logging.Logger;
import java.util.stream.Stream;

/**
 * Reads the skills and agents of the company and of a team space (E4.1) under
 * the team spaces directory: {@code <directory>/.foundry/skills/} for the
 * company (no team space is named {@code .foundry}), then
 * {@code <directory>/<team space>/.foundry/skills/} for the team space alone
 * (§11 Isolation). In each, a folder {@code <name>/} holding a {@code SKILL.md}
 * is a skill and a file {@code <name>.agent.md} an agent; other entries are
 * ignored, and only the first {@value #MOST_ENTRIES} entries in name order are
 * looked at. A {@code skills/} folder whose real path leaves its own folder is
 * not read; an entry that is a symbolic link, and a file that is not a regular
 * file of at most {@value #LARGEST} bytes in UTF-8 with a front matter
 * ({@link SkillFileText}), read as not readable. Each skill carries the commit
 * of its folder's checkout ({@link GitCheckout}). Anti-Corruption Layer: no
 * YAML or file-system type leaves it; never fails, and never logs a skill's
 * content.
 */
public final class FileSystemTeamSkills implements TeamSkillFiles {
   static final int MOST_ENTRIES = 64;
   static final int LARGEST = 64 * 1024;
   private static final String SKILLS = ".foundry/skills";
   private static final String SKILL_FILE = "SKILL.md";
   private static final String AGENT_SUFFIX = ".agent.md";
   private static final Logger LOG = Logger.getLogger(FileSystemTeamSkills.class.getName());

   private final Path directory;

   public FileSystemTeamSkills(Path directory) {
      this.directory = directory;
   }

   @Override
   public List<SkillReading> skillsOf(TeamSpaceId teamSpaceId) {
      return Stream.concat(readings(SkillScope.COMPANY, directory),
            readings(SkillScope.TEAM, directory.resolve(teamSpaceId.value()))).toList();
   }

   private Stream<SkillReading> readings(SkillScope scope, Path folder) {
      Path skills = folder.resolve(SKILLS);
      if (!Files.isDirectory(skills, LinkOption.NOFOLLOW_LINKS) || !inside(folder, skills)) {
         return Stream.empty();
      }
      SkillVersion version = GitCheckout.headOf(folder);
      try (Stream<Path> entries = Files.list(skills)) {
         List<Path> sorted = entries.sorted().toList();
         if (sorted.size() > MOST_ENTRIES) {
            LOG.warning(() -> "Only the first " + MOST_ENTRIES + " entries of a "
                  + scope.name().toLowerCase(java.util.Locale.ROOT) + " skills folder are read");
         }
         return sorted.stream().limit(MOST_ENTRIES).flatMap(entry -> reading(scope, version, entry)).toList().stream();
      } catch (IOException | RuntimeException unreadable) {
         LOG.warning(() -> "A skills folder cannot be listed: " + unreadable.getClass().getSimpleName());
         return Stream.empty();
      }
   }

   private static Stream<SkillReading> reading(SkillScope scope, SkillVersion version, Path entry) {
      String name = entry.getFileName().toString();
      if (Files.isSymbolicLink(entry)) {
         return Stream.of(SkillReading.unreadable(source(scope, version, name)));
      }
      if (Files.isDirectory(entry, LinkOption.NOFOLLOW_LINKS)) {
         return skill(scope, version, entry.resolve(SKILL_FILE), name + "/" + SKILL_FILE);
      }
      if (name.endsWith(AGENT_SUFFIX)) {
         return Stream.of(read(source(scope, version, name), entry));
      }
      return Stream.empty();
   }

   /** A folder without {@code SKILL.md} is no skill; one with it is read. */
   private static Stream<SkillReading> skill(SkillScope scope, SkillVersion version, Path file, String relative) {
      if (!Files.exists(file, LinkOption.NOFOLLOW_LINKS)) {
         return Stream.empty();
      }
      return Stream.of(read(source(scope, version, relative), file));
   }

   private static SkillReading read(SkillSource source, Path file) {
      return new SkillReading(source, BoundedFile.text(file, LARGEST).flatMap(SkillFileText::content));
   }

   private static SkillSource source(SkillScope scope, SkillVersion version, String relative) {
      return new SkillSource(new SkillPlace(scope, SKILLS + "/" + relative), version);
   }

   private static boolean inside(Path folder, Path skills) {
      try {
         return skills.toRealPath().startsWith(folder.toRealPath());
      } catch (IOException unreadable) {
         return false;
      }
   }
}
