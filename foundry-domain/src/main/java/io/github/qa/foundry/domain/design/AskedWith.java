package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Objects;

/**
 * What the AI is asked with, beside the gaps (E1.7, E4.1): the model of the
 * provider and the skills sent, each as the AI reads it (its name, description
 * and instructions). Another model, or a skill whose text a pull request
 * changed, changes what the AI would answer: the outputs written with the
 * former ones are asked again. A commit that left every skill as it was changes
 * nothing.
 */
public record AskedWith(String model, List<String> skills) {
   public AskedWith {
      Objects.requireNonNull(model, "model");
      skills = List.copyOf(skills);
   }

   /** The text the print of an operation is computed from. */
   String text() {
      return model + '\n' + String.join("\n", skills);
   }
}
