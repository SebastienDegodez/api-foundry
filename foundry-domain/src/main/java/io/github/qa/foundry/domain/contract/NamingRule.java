package io.github.qa.foundry.domain.contract;

import java.util.List;

/**
 * {@code audit.naming v1} (naming, warning): each group of names that read the
 * same words but are spelt differently ({@code orderId / order_id}), at the
 * first use of each spelling (E1.9).
 */
public final class NamingRule implements AuditRule {
   private static final RuleDescriptor DESCRIPTOR = new RuleDescriptor(new RuleIdentity("audit.naming", 1),
         RuleFamily.NAMING);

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
      return contract.names().conflicts().stream()
            .map(conflict -> new Observation(FindingArguments.of(conflict.joined()), conflict.locations())).toList();
   }
}
