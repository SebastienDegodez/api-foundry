package io.github.qa.foundry.application.design.command;

import io.github.qa.foundry.domain.teamcontext.TeamSkill;
import io.github.qa.foundry.domain.teamcontext.TeamSkills;
import java.util.List;

/**
 * The skill of an AI call as its journal keeps it (§11 Audit, E4.1):
 * {@value #GAP_FILLING}, Foundry's own gap filling, when no skill of the
 * company or of the team was sent; otherwise the skills sent,
 * {@code <name>@<commit>} separated by {@code , }, as many as hold in
 * {@value #LONGEST} characters with {@code … and <n> more} after them. Never a
 * skill's instructions.
 */
final class AiCallSkills {
   static final String GAP_FILLING = "gap-filling";
   static final int LONGEST = 512;
   private static final String SEPARATOR = ", ";
   /** Room kept for « … and <n> more », n at most 20. */
   private static final int MORE = 16;

   private AiCallSkills() {
   }

   static String of(TeamSkills skills) {
      List<String> citations = skills.skills().stream().map(TeamSkill::citation).toList();
      if (citations.isEmpty()) {
         return GAP_FILLING;
      }
      String all = String.join(SEPARATOR, citations);
      if (all.length() <= LONGEST) {
         return all;
      }
      StringBuilder kept = new StringBuilder(citations.getFirst());
      int written = 1;
      while (written < citations.size()
            && kept.length() + SEPARATOR.length() + citations.get(written).length() <= LONGEST - MORE) {
         kept.append(SEPARATOR).append(citations.get(written++));
      }
      return kept + " … and " + (citations.size() - written) + " more";
   }
}
