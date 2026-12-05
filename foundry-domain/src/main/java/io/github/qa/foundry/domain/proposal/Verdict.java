package io.github.qa.foundry.domain.proposal;

/**
 * What a person decides on an item, and why (E1.13, E5.1): an acceptance, a
 * rejection or a correction, never a pending state.
 */
public record Verdict(VerdictKind decision, DecisionReason reason) {
   /** An acceptance, with no reason. */
   public static Verdict accepted() {
      return new Verdict(VerdictKind.ACCEPTED, DecisionReason.none());
   }

   /**
    * A correction, the journal keeping the value it replaced and the new one
    * (E5.1).
    */
   public static Verdict corrected(DecisionReason reason) {
      return new Verdict(VerdictKind.CORRECTED, reason);
   }

   /**
    * An acceptance by the team's explicit rule, the journal keeping the score and
    * the threshold it relied on (E4.3).
    */
   public static Verdict automaticallyAccepted(DecisionReason reason) {
      return new Verdict(VerdictKind.AUTOMATICALLY_ACCEPTED, reason);
   }

   /**
    * The cancellation of an automatic acceptance by a person, the journal keeping
    * the withdrawal it proposed, if any (E4.3).
    */
   public static Verdict acceptanceCancelled(DecisionReason reason) {
      return new Verdict(VerdictKind.ACCEPTANCE_CANCELLED, reason);
   }

   /**
    * The merge, by the team's explicit rule, of the pull request delivering the
    * item, the journal keeping the pull request and the merge commit (E4.3).
    */
   public static Verdict automaticallyMerged(DecisionReason reason) {
      return new Verdict(VerdictKind.AUTOMATICALLY_MERGED, reason);
   }

   /**
    * The team's rule gives the merge of the pull request delivering the item up,
    * the journal keeping why (E4.3, PRD §11 Audit).
    */
   public static Verdict automaticMergeStopped(DecisionReason reason) {
      return new Verdict(VerdictKind.AUTOMATIC_MERGE_STOPPED, reason);
   }

   /**
    * The opening, by a person, of the pull request delivering the item, the
    * journal keeping its address (E1.5, E1.13).
    */
   public static Verdict pullRequestOpened(DecisionReason address) {
      return new Verdict(VerdictKind.PULL_REQUEST_OPENED, address);
   }

   /** A rejection, for that reason. */
   public static Verdict rejected(DecisionReason reason) {
      return new Verdict(VerdictKind.REJECTED, reason);
   }
}
