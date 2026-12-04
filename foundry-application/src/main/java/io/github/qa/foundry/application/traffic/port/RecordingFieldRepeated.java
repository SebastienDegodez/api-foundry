package io.github.qa.foundry.application.traffic.port;

/**
 * A recording that holds a field a reader reads twice in one object (two
 * {@code headers} of one request, two {@code log}): no browser exports one, and
 * reading both would let a file pass the bounds of one (E2.17, §11 Innocuité).
 * Its field is one of the names the reader reads, never the file's text.
 */
public final class RecordingFieldRepeated extends RuntimeException {
   private final String field;

   public RecordingFieldRepeated(String field) {
      super("A HAR field repeated: " + field, null, false, false);
      this.field = field;
   }

   public String field() {
      return field;
   }
}
