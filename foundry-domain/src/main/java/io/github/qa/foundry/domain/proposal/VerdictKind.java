package io.github.qa.foundry.domain.proposal;

/**
 * What the journal records a person did on an item (E1.13, E5.1), apart from
 * the item's own {@link Decision}: an acceptance or a rejection decides the
 * item, a correction sends it back to pending (P-I8). The team's explicit rule
 * accepts an item automatically, and a person cancels that acceptance, which
 * sends the item back to pending (E4.3). The team's rule of automatic merge
 * merges the pull request of an item, or stops trying: neither changes its
 * decision (E4.3, E1.13). A person opens the pull request delivering an item,
 * which changes no decision either (E1.5, E1.13).
 */
public enum VerdictKind {
   ACCEPTED(Decision.ACCEPTED), REJECTED(Decision.REJECTED), CORRECTED(Decision.PENDING), AUTOMATICALLY_ACCEPTED(
         Decision.AUTOMATICALLY_ACCEPTED), ACCEPTANCE_CANCELLED(Decision.PENDING), AUTOMATICALLY_MERGED(
               Decision.AUTOMATICALLY_ACCEPTED), AUTOMATIC_MERGE_STOPPED(
                     Decision.AUTOMATICALLY_ACCEPTED), PULL_REQUEST_OPENED(Decision.ACCEPTED);

   private final Decision itemDecision;

   VerdictKind(Decision itemDecision) {
      this.itemDecision = itemDecision;
   }

   /** The decision the item holds once this verdict is taken. */
   public Decision itemDecision() {
      return itemDecision;
   }
}
