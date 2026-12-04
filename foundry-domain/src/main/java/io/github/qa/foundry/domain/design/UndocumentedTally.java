package io.github.qa.foundry.domain.design;

import java.util.LinkedHashMap;
import java.util.List;
import java.util.SequencedMap;

/**
 * The operations the calls of a bound flow used and the contract does not
 * document, by method and decided pattern in the order their first call
 * arrived, each with its calls; at most {@value #ROWS}, the calls of the others
 * counted. An operation whose method OpenAPI does not name, or whose pattern
 * holds a segment longer than {@value #LONGEST_SEGMENT} characters or that
 * reads as a value ({@link ValueLikeName}), is never kept: its calls are
 * counted withheld (§11 Données).
 */
final class UndocumentedTally {
   static final int ROWS = 100;
   static final int LONGEST_SEGMENT = 128;

   private final SequencedMap<String, UndocumentedOperation> operations = new LinkedHashMap<>();
   private int calls;

   void add(CallTarget target, String status, DecidedPattern pattern, CoverageOmissions omissions) {
      calls++;
      TrafficOperation operation = new TrafficOperation(target.method(), pattern.pattern());
      if (withheld(operation)) {
         omissions.add(CoverageOmission.WITHHELD_OPERATION, 1);
         return;
      }
      if (operations.containsKey(operation.key()) || operations.size() < ROWS) {
         operations.merge(operation.key(), new UndocumentedOperation(new DecidedOperation(operation, pattern.status()),
               ObservedStatuses.of(status)), UndocumentedOperation::plus);
         return;
      }
      omissions.add(CoverageOmission.UNDOCUMENTED_CALL, 1);
   }

   private static boolean withheld(TrafficOperation operation) {
      return !operation.described() || operation.pattern().segments().stream().map(PatternSegment::text)
            .anyMatch(text -> text.length() > LONGEST_SEGMENT || ValueLikeName.reads(text));
   }

   /** Every call it was given, listed, withheld or past the rows. */
   int calls() {
      return calls;
   }

   List<UndocumentedOperation> operations() {
      return List.copyOf(operations.values());
   }
}
