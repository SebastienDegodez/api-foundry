package io.github.qa.foundry.domain.design;

import java.util.Optional;

/**
 * What correlates an observed call: the value of the correlation header it
 * carries and its trace id, either absent; a value blank or longer than
 * {@value #LONGEST} characters reads as absent. Compared, never written (§11
 * Données).
 */
public record CallMarks(Optional<String> header, Optional<String> trace) {
   static final int LONGEST = 256;

   public CallMarks {
      header = header.filter(CallMarks::readable);
      trace = trace.filter(CallMarks::readable);
   }

   private static boolean readable(String value) {
      return !value.isBlank() && value.length() <= LONGEST;
   }
}
