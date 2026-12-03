package io.github.qa.foundry.domain.contract;

import java.util.List;

/**
 * {@code audit.references v1} (validity, error): each local {@code $ref} whose
 * pointer the document does not declare, at the place it is written, naming the
 * reference (E1.9).
 */
public final class ReferencesRule implements AuditRule {
   private static final RuleDescriptor DESCRIPTOR = new RuleDescriptor(new RuleIdentity("audit.references", 1),
         RuleFamily.VALIDITY);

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
      return contract.references().unresolved().stream().map(
            reference -> new Observation(FindingArguments.of(reference.target()), Locations.of(reference.location())))
            .toList();
   }
}
