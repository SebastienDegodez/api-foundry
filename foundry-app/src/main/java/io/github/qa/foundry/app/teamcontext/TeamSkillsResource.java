package io.github.qa.foundry.app.teamcontext;

import io.github.qa.foundry.app.shared.CallerTeamSpace;
import io.github.qa.foundry.application.teamcontext.query.ListTeamSkills;
import io.github.qa.foundry.application.teamcontext.query.ListTeamSkillsHandler;
import io.github.qa.foundry.application.teamcontext.query.TeamSkillList;
import jakarta.ws.rs.GET;
import jakarta.ws.rs.Path;
import jakarta.ws.rs.Produces;
import jakarta.ws.rs.core.MediaType;
import java.util.List;

/**
 * Zone 5 of the Context screen, « Skills and agents » (E4.1): the skills and
 * agents of the company and of the caller's team space, without their
 * instructions, and the files refused with the code of their reason, which the
 * screen shows in the person's language. Read only: a skill changes by pull
 * request in the repository.
 */
@Path("/api/skills")
@Produces(MediaType.APPLICATION_JSON)
public class TeamSkillsResource {
   private final ListTeamSkillsHandler listSkills;
   private final CallerTeamSpace caller;

   public TeamSkillsResource(ListTeamSkillsHandler listSkills, CallerTeamSpace caller) {
      this.listSkills = listSkills;
      this.caller = caller;
   }

   @GET
   public SkillsView skills() {
      TeamSkillList list = listSkills.handle(new ListTeamSkills(caller.teamSpaceId()));
      return new SkillsView(list.skills().stream().map(TeamSkillsResource::view).toList(), list.refused());
   }

   private static SkillView view(TeamSkillList.ListedSkill skill) {
      return new SkillView(skill.name(), skill.from(), skill.kind(), skill.file(), skill.description(),
            skill.commit().orElse(null));
   }

   /** The skills and agents of the space, and the files refused. */
   public record SkillsView(List<SkillView> skills, List<TeamSkillList.RefusedSkill> refused) {
   }

   /** A skill or an agent: its commit is null when its folder is no checkout. */
   public record SkillView(String name, String from, String kind, String file, String description, String commit) {
   }
}
