package io.github.qa.foundry.application.teamcontext.query;

import java.util.List;
import java.util.Optional;

/**
 * Read model of the Context screen's zone 5 (E4.1): each skill or agent the
 * team space applies through its AI, without its instructions, and each file
 * refused with its reason.
 */
public record TeamSkillList(List<ListedSkill> skills, List<RefusedSkill> refused) {
   public TeamSkillList {
      skills = List.copyOf(skills);
      refused = List.copyOf(refused);
   }

   /**
    * A skill or an agent: its name, where it comes from ({@code company} or
    * {@code team}), its kind ({@code skill} or {@code agent}), its file, its
    * description and the commit it was read at, if any.
    */
   public record ListedSkill(String name, String from, String kind, String file, String description,
         Optional<String> commit) {
   }

   /** A refused file: where it comes from, its path and the code of its reason. */
   public record RefusedSkill(String from, String file, String reason) {
   }
}
