package io.github.qa.foundry.domain.proposal;

/**
 * Refusal of an approval while review items await a decision (P-I1). Carries
 * the reason's parameter.
 */
public final class ApprovalRefused extends RuntimeException {
   private final int pendingCount;

   public ApprovalRefused(int pendingCount) {
      super("ApprovalRefused");
      this.pendingCount = pendingCount;
   }

   public int pendingCount() {
      return pendingCount;
   }
}
