package io.github.qa.foundry.domain.proposal;

/**
 * Refusal of a download from a proposal that has no approved snapshot (P-I2).
 */
public final class ArchiveUnavailable extends RuntimeException {
   public ArchiveUnavailable() {
      super("ArchiveUnavailable");
   }
}
