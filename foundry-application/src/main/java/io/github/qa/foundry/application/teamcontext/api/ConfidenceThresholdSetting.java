package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.domain.teamcontext.ConfidenceThreshold;

/**
 * Published record: the confidence threshold of a team space (E4.3, E5.3) and
 * whether its {@code config.yaml} writes it as a threshold. A configuration
 * that names none has the default 0.80, valid; one that writes something else
 * ({@code 0.955}, {@code 95%}), or cannot be read, has the default 0.80 too,
 * marked not valid, so that nothing is decided automatically on it.
 */
public record ConfidenceThresholdSetting(ConfidenceThreshold threshold, boolean valid) {
   static ConfidenceThresholdSetting written(ConfidenceThreshold threshold) {
      return new ConfidenceThresholdSetting(threshold, true);
   }

   static ConfidenceThresholdSetting invalid() {
      return new ConfidenceThresholdSetting(ConfidenceThreshold.unset(), false);
   }
}
