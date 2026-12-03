package io.github.qa.foundry.domain.traffic;

/**
 * What one recording gives the log of a team space: the exchanges of its calls
 * in scope and the entries it ignored (E2.17).
 */
public record RecordingImport(Exchanges exchanges, IgnoredEntries ignored) {
   /** Its exchanges as a reception of the same model as an export's. */
   public Reception reception() {
      return new Reception(exchanges, new IgnoredSpans(0));
   }

   /** Whether it gives the log any exchange. */
   public boolean any() {
      return exchanges.count() > 0;
   }
}
