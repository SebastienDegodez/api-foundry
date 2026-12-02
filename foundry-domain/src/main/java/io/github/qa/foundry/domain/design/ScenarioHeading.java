package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.Optional;

/**
 * What heads a scenario (E1.3): its title, and the operation its
 * {@code @operation:VERB_/path} tag names, if any.
 */
public record ScenarioHeading(ScenarioTitle title, Optional<OperationKey> taggedOperation) {
   ScenarioReference reference() {
      return title.reference();
   }

   String name() {
      return title.name();
   }
}
