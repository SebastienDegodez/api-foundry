package io.github.qa.foundry.application.feature.teamskills;

import io.github.qa.foundry.application.teamcontext.port.TeamSkillFiles;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.SkillContent;
import io.github.qa.foundry.domain.teamcontext.SkillHeading;
import io.github.qa.foundry.domain.teamcontext.SkillPlace;
import io.github.qa.foundry.domain.teamcontext.SkillReading;
import io.github.qa.foundry.domain.teamcontext.SkillScope;
import io.github.qa.foundry.domain.teamcontext.SkillSource;
import io.github.qa.foundry.domain.teamcontext.SkillVersion;
import java.util.ArrayList;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;

/**
 * The skill files of the company and of each team space, in memory (internal
 * gateway, in-memory by policy), each as the file system adapter reads it: a
 * {@code <name>/SKILL.md} with its front matter and instructions at a commit.
 * It counts its readings, so that a scenario sees a generation without AI read
 * none. The files themselves (links, sizes, front matter, commit) are proven by
 * FileSystemTeamSkillsTest and end to end by TeamSkillsIT.
 */
final class InMemoryTeamSkillFiles implements TeamSkillFiles {
   private final Map<String, SkillReading> company = new LinkedHashMap<>();
   private final Map<String, SkillReading> team = new LinkedHashMap<>();
   private final List<TeamSpaceId> readings = new ArrayList<>();

   void company(String name, Optional<String> description, String instructions, SkillVersion version) {
      company.put(name, reading(SkillScope.COMPANY, name, description, instructions, version));
   }

   void team(String name, Optional<String> description, String instructions, SkillVersion version) {
      team.put(name, reading(SkillScope.TEAM, name, description, instructions, version));
   }

   /** How many times the skills were read. */
   int readings() {
      return readings.size();
   }

   @Override
   public List<SkillReading> skillsOf(TeamSpaceId teamSpaceId) {
      readings.add(teamSpaceId);
      List<SkillReading> all = new ArrayList<>(company.values());
      all.addAll(team.values());
      return all;
   }

   private static SkillReading reading(SkillScope scope, String name, Optional<String> description, String instructions,
         SkillVersion version) {
      return new SkillReading(new SkillSource(new SkillPlace(scope, ".foundry/skills/" + name + "/SKILL.md"), version),
            Optional.of(new SkillContent(new SkillHeading(Optional.of(name), description), instructions)));
   }
}
