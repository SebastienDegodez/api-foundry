package io.github.qa.foundry.application.design.port;

import java.util.List;
import java.util.Optional;

/**
 * What an AI engine answered: the model version that answered and, per gap in
 * the order of the question, the JSON value it proposes, if any. Untrusted.
 */
public record AiAnswer(String model, List<Optional<String>> values) {
   public AiAnswer {
      values = List.copyOf(values);
   }
}
