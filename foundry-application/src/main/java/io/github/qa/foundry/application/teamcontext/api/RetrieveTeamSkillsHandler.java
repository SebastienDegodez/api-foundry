package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.application.teamcontext.port.TeamSkillFiles;
import io.github.qa.foundry.domain.teamcontext.TeamSkills;

/**
 * Handles {@link RetrieveTeamSkills} (E4.1): the company's and the team space's
 * skill files, read again on every call, loaded as {@link TeamSkills}; a
 * malformed file is refused naming it, never failing the query.
 */
public final class RetrieveTeamSkillsHandler {
   private final TeamSkillFiles files;

   public RetrieveTeamSkillsHandler(TeamSkillFiles files) {
      this.files = files;
   }

   public TeamSkills handle(RetrieveTeamSkills query) {
      return TeamSkills.loaded(files.skillsOf(query.teamSpaceId()));
   }
}
