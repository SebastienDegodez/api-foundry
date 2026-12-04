package io.github.qa.foundry.domain.design;

import java.util.LinkedHashMap;
import java.util.List;
import java.util.SequencedMap;

/**
 * The query parameters the calls of an operation carried, by name in the order
 * they first appeared, each with the number of calls that carried it; at most
 * {@value #NAMES} names of at most {@value #LONGEST_NAME} characters, never a
 * hidden one. Only names are kept, never a value; a name that reads as a value
 * ({@link ValueLikeName}: {@code ?sk_live_abc}) or past the limits is left out
 * and counted.
 */
final class QueryTally {
   static final int NAMES = 50;
   static final int LONGEST_NAME = 128;
   private static final String QUERY = "query";

   private final SequencedMap<String, Integer> counts = new LinkedHashMap<>();
   private final HiddenParameters hidden;

   QueryTally(HiddenParameters hidden) {
      this.hidden = hidden;
   }

   void add(ObservedCall call, InferenceBudget budget) {
      call.request().input().queryParameters().keySet().stream().filter(name -> !name.isBlank())
            .filter(name -> !hidden.hides(name)).forEach(name -> count(name, budget));
   }

   private void count(String name, InferenceBudget budget) {
      boolean kept = counts.containsKey(name)
            || counts.size() < NAMES && name.length() <= LONGEST_NAME && !ValueLikeName.reads(name);
      if (kept) {
         counts.merge(name, 1, Integer::sum);
      }
      budget.omit(Omission.QUERY_NAME, kept ? 0 : 1);
   }

   /** Its parameters, a parameter required when every call carried it. */
   List<DocumentNode> parameters(int calls) {
      return counts.entrySet().stream()
            .map(entry -> (DocumentNode) OperationCalls.parameter(entry.getKey(), QUERY, entry.getValue() == calls))
            .toList();
   }

   void fields(int calls, List<InferredField> into) {
      counts.forEach((name, count) -> into
            .add(new InferredField(new SchemaPath(QUERY, name), new FieldObservation(new Presence(count, calls),
                  new KindShares(List.of(new KindShare(ObservedKind.STRING, count)))))));
   }
}
