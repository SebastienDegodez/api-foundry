package io.github.qa.foundry.application.traffic.port;

/**
 * A HAR file past one of the bounds its reader keeps (E2.17, §11 Innocuité):
 * more entries than it reads, a value longer than it reads, or more tokens than
 * it walks. Refused whole, never read past its bound.
 */
public final class RecordingTooLarge extends RuntimeException {
   /** Which bound the file passed. */
   public enum Bound {
      ENTRIES, VALUE_CHARACTERS, TOKENS
   }

   private final Bound bound;
   private final long limit;

   public RecordingTooLarge(Bound bound, long limit) {
      super("A HAR file past its bound of " + limit + " " + bound, null, false, false);
      this.bound = bound;
      this.limit = limit;
   }

   public Bound bound() {
      return bound;
   }

   public long limit() {
      return limit;
   }
}
