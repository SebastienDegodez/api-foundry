package io.github.qa.foundry.application.traffic.port;

/**
 * A HAR file holding more entries than Foundry reads (E2.17, §11 Innocuité):
 * refused whole, never read past its bound.
 */
public final class RecordingTooLarge extends RuntimeException {
   private final int entryLimit;

   public RecordingTooLarge(int entryLimit) {
      super("More than " + entryLimit + " entries in one HAR file", null, false, false);
      this.entryLimit = entryLimit;
   }

   public int entryLimit() {
      return entryLimit;
   }
}
