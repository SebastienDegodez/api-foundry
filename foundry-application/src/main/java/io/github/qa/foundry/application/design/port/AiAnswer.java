package io.github.qa.foundry.application.design.port;

import java.util.List;
import java.util.Optional;

/**
 * What an AI engine answered: the model version that answered and, per gap in
 * the order of the question, the JSON value it proposes, if any, and the name
 * of the skill it says it applied, if any (E4.1). Untrusted.
 */
public record AiAnswer(String model, List<Optional<String>> values, List<Optional<String>> skills) {
   public AiAnswer {
      values = List.copyOf(values);
      skills = List.copyOf(skills);
   }

   /** An answer naming no skill for any gap. */
   public AiAnswer(String model, List<Optional<String>> values) {
      this(model, values, values.stream().map(value -> Optional.<String>empty()).toList());
   }

   /** The skill named for the gap at this index, if any. */
   public Optional<String> skillAt(int index) {
      if (index >= skills.size()) {
         return Optional.empty();
      }
      return skills.get(index);
   }
}
