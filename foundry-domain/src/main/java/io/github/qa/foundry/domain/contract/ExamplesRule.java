package io.github.qa.foundry.domain.contract;

import java.util.List;

/**
 * {@code audit.examples v1} (examples, warning): the operations whose responses
 * have a body and none of them an example, as one finding (E1.9).
 */
public final class ExamplesRule implements AuditRule {
   private static final RuleDescriptor DESCRIPTOR = new RuleDescriptor(new RuleIdentity("audit.examples", 1),
         RuleFamily.EXAMPLES);

   @Override
   public RuleDescriptor descriptor() {
      return DESCRIPTOR;
   }

   @Override
   public RuleLevel level() {
      return RuleLevel.WARNING;
   }

   @Override
   public List<Observation> observe(ContractOutline contract) {
      List<Location> lacking = contract.operations().values().stream()
            .filter(operation -> operation.responses().lackExamples()).map(OperationOutline::location).toList();
      return lacking.stream().findFirst()
            .map(first -> List.of(new Observation(FindingArguments.none(), new Locations(lacking))))
            .orElseGet(List::of);
   }
}
