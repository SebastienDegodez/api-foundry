package io.github.qa.foundry.application.teamcontext.port;

import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.SkillReading;
import java.util.List;

/**
 * Reads the skill and agent files of the company and of a team space (E4.1):
 * the company's {@code .foundry/skills/}, read by every team space, then the
 * team space's own (§11 Isolation), each file with where it is, the commit its
 * folder is at and what it says, or as not readable. Read again at each call,
 * so that a skill a pull request changed is read at its new version.
 */
public interface TeamSkillFiles {
   List<SkillReading> skillsOf(TeamSpaceId teamSpaceId);

   /** No skill anywhere: an instance that reads no skill file. */
   static TeamSkillFiles none() {
      return teamSpaceId -> List.of();
   }
}
