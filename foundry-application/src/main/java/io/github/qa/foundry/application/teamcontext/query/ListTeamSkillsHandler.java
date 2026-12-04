package io.github.qa.foundry.application.teamcontext.query;

import io.github.qa.foundry.application.teamcontext.port.TeamSkillFiles;
import io.github.qa.foundry.application.teamcontext.query.TeamSkillList.ListedSkill;
import io.github.qa.foundry.application.teamcontext.query.TeamSkillList.RefusedSkill;
import io.github.qa.foundry.domain.teamcontext.SkillRefusal;
import io.github.qa.foundry.domain.teamcontext.SkillScope;
import io.github.qa.foundry.domain.teamcontext.TeamSkill;
import io.github.qa.foundry.domain.teamcontext.TeamSkills;
import java.util.Locale;

/**
 * Handles {@link ListTeamSkills} (E4.1): the same reading as a generation's,
 * the company's skill files and the caller's team space's only (§11 Isolation);
 * the instructions are never listed.
 */
public final class ListTeamSkillsHandler {
   private final TeamSkillFiles files;

   public ListTeamSkillsHandler(TeamSkillFiles files) {
      this.files = files;
   }

   public TeamSkillList handle(ListTeamSkills query) {
      TeamSkills loaded = TeamSkills.loaded(files.skillsOf(query.teamSpaceId()));
      return new TeamSkillList(loaded.skills().stream().map(ListTeamSkillsHandler::listed).toList(),
            loaded.refusals().stream().map(ListTeamSkillsHandler::refused).toList());
   }

   private static ListedSkill listed(TeamSkill skill) {
      return new ListedSkill(skill.name().value(), from(skill.place().scope()),
            skill.place().kind().name().toLowerCase(Locale.ROOT), skill.place().file(), skill.description(),
            skill.version().commit());
   }

   private static RefusedSkill refused(SkillRefusal refusal) {
      return new RefusedSkill(from(refusal.place().scope()), refusal.place().file(), refusal.defect().reason());
   }

   private static String from(SkillScope scope) {
      return scope.name().toLowerCase(Locale.ROOT);
   }
}
