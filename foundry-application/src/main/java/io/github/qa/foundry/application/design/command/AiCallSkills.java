package io.github.qa.foundry.application.design.command;

import io.github.qa.foundry.domain.teamcontext.TeamSkill;
import io.github.qa.foundry.domain.teamcontext.TeamSkills;
import java.util.stream.Collectors;

/**
 * The skill of an AI call as its journal keeps it (§11 Audit, E4.1):
 * {@value #GAP_FILLING}, Foundry's own gap filling, when no skill of the
 * company or of the team was sent; otherwise the skills sent,
 * {@code <name>@<commit>} separated by {@code , }, at most {@value #LONGEST}
 * characters, then {@code … and <n> more}. Never a skill's instructions.
 */
final class AiCallSkills {
   static final String GAP_FILLING = "gap-filling";
   static final int LONGEST = 512;

   private AiCallSkills() {
   }

   static String of(TeamSkills skills) {
      if (skills.skills().isEmpty()) {
         return GAP_FILLING;
      }
      StringBuilder kept = new StringBuilder();
      int written = 0;
      for (TeamSkill skill : skills.skills()) {
         String next = (written == 0 ? "" : ", ") + skill.citation();
         if (kept.length() + next.length() > LONGEST - 20) {
            return kept + " … and " + (skills.skills().size() - written) + " more";
         }
         kept.append(next);
         written++;
      }
      return kept.toString();
   }
}
