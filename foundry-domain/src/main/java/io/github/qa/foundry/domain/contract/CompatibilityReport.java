package io.github.qa.foundry.domain.contract;

import java.util.Optional;

/**
 * What {@code diff.classifier v1} says of a proposed contract (E1.14): its
 * classified changes, and the version of the contract it replaces, from which
 * the next one is suggested.
 */
public record CompatibilityReport(ClassifiedChanges changes, ContractVersion current) {
   public Compatibility compatibility() {
      return changes.compatibility();
   }

   /**
    * The version the proposed contract calls for: the next major one when a change
    * breaks a consumer; none when the current version is not numbered.
    */
   public Optional<ContractVersion> suggested() {
      return current.next(compatibility().bump());
   }
}
