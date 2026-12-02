package io.github.qa.foundry.domain.proposal;

/**
 * What the journal records a person did on an item (E1.13, E5.1), apart from
 * the item's own {@link Decision}: an acceptance or a rejection decides the
 * item, a correction sends it back to pending (P-I8).
 */
public enum VerdictKind {
   ACCEPTED(Decision.ACCEPTED), REJECTED(Decision.REJECTED), CORRECTED(Decision.PENDING);

   private final Decision itemDecision;

   VerdictKind(Decision itemDecision) {
      this.itemDecision = itemDecision;
   }

   /** The decision the item holds once this verdict is taken. */
   public Decision itemDecision() {
      return itemDecision;
   }
}
