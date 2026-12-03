package io.github.qa.foundry.domain.contract;

import java.util.List;

/**
 * {@code audit.error-responses v1} (error responses, error): each operation
 * that declares no client error response, {@code 4XX} or {@code 400} to
 * {@code 499} (E1.9).
 */
public final class ErrorResponsesRule implements AuditRule {
   private static final RuleDescriptor DESCRIPTOR = new RuleDescriptor(new RuleIdentity("audit.error-responses", 1),
         RuleFamily.ERROR_RESPONSES);

   @Override
   public RuleDescriptor descriptor() {
      return DESCRIPTOR;
   }

   @Override
   public RuleLevel level() {
      return RuleLevel.ERROR;
   }

   @Override
   public List<Observation> observe(ContractOutline contract) {
      return contract.operations().values().stream().filter(operation -> !operation.responses().declareClientError())
            .map(operation -> new Observation(FindingArguments.none(), Locations.of(operation.location()))).toList();
   }
}
