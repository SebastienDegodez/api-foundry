package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.Comparator;
import java.util.List;
import java.util.Optional;

/**
 * The operations of a contract as templates, in contract order. A call belongs
 * to the matching operation with the fewest path parameters, an exact path
 * before a template ({@code /pastry/history} before {@code /pastry/{name}}),
 * the first in contract order on a tie (E2.3).
 */
public final class OperationTemplates {
   private final List<OperationTemplate> templates;

   public OperationTemplates(List<OperationKey> operations) {
      this.templates = operations.stream().map(OperationTemplate::new).toList();
   }

   /**
    * The match of the call; a path a person kept fixed matches only a template
    * without parameter (E2.12).
    */
   Optional<OperationMatch> match(CallTarget call, PathDecisions decisions) {
      boolean fixed = decisions.keepsFixed(new ObservedPath(call.path()));
      return templates.stream().filter(template -> !fixed || template.exact())
            .flatMap(template -> template.match(call).stream())
            .min(Comparator.comparingInt(match -> match.values().count()));
   }
}
