package io.github.qa.foundry.application.design.port;

import io.github.qa.foundry.domain.design.AiScore;
import io.github.qa.foundry.domain.shared.AiProvider;

/**
 * One AI call, as the journal keeps it (§11 Audit): the provider asked, the
 * model version that answered, the skill it was asked to apply, what it was
 * sent (the gaps' operation, path and name, never a value), its score, and why
 * it was made (E1.7).
 */
public record AiCalled(AiProvider provider, String model, String skill, String input, AiScore score,
      AiCallReason reason) {
   /** A call about gaps no written output answers yet. */
   public AiCalled(AiProvider provider, String model, String skill, String input, AiScore score) {
      this(provider, model, skill, input, score, AiCallReason.UNWRITTEN_GAPS);
   }
}
