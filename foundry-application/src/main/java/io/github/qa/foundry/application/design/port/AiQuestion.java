package io.github.qa.foundry.application.design.port;

import io.github.qa.foundry.domain.shared.AiProvider;
import java.util.List;

/**
 * What an AI engine is asked: the provider to ask, the gaps of one generation
 * in their order, and the skills of the company and of the team it applies
 * (E4.1). No value is ever part of it.
 */
public record AiQuestion(AiProvider provider, List<AskedField> fields, List<AskedSkill> skills) {
   public AiQuestion {
      fields = List.copyOf(fields);
      skills = List.copyOf(skills);
   }

   /** The question of a team space without skill. */
   public AiQuestion(AiProvider provider, List<AskedField> fields) {
      this(provider, fields, List.of());
   }
}
