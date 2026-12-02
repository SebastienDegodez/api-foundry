package io.github.qa.foundry.domain.proposal;

/**
 * Refusal of a correction whose value the schema of the contract refuses at its
 * path (E5.5): nothing changes, nothing is journaled.
 */
public final class CorrectedValueOutOfContract extends RuntimeException {
   private final String path;
   private final transient ConformanceFindings findings;

   public CorrectedValueOutOfContract(String path, ConformanceFindings findings) {
      super("CorrectedValueOutOfContract");
      this.path = path;
      this.findings = findings;
   }

   /** The path the correction named. */
   public String path() {
      return path;
   }

   /** What the contract says of the value. */
   public ConformanceFindings findings() {
      return findings;
   }
}
