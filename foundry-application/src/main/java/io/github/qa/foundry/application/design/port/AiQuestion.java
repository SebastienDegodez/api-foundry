package io.github.qa.foundry.application.design.port;

import io.github.qa.foundry.domain.shared.AiProvider;
import java.util.List;

/**
 * What an AI engine is asked: the provider to ask and the gaps of one
 * generation, in their order. No value is ever part of it.
 */
public record AiQuestion(AiProvider provider, List<AskedField> fields) {
   public AiQuestion {
      fields = List.copyOf(fields);
   }
}
