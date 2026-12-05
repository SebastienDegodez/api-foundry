package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.SequencedMap;

/**
 * The query parameters the matched calls carried and their operations do not
 * declare, by operation and name in the order they first appeared, each with
 * the calls that carried it; at most {@value #ROWS}, the uses of the others
 * counted. A name that carries a credential, or that {@link ObservedName} does
 * not list (not plain, longer than 64 characters, shaped like a secret or
 * reading as a value), is never kept: it is counted withheld (§11 Données). A
 * name in brackets, as a deep object or an array writes it
 * ({@code filter[status]}, {@code ids[]}), is declared when the operation
 * declares it as written or the name before its brackets; otherwise it is
 * listed once by that name ({@code filter}, {@code ids}).
 */
final class ParameterTally {
   static final int ROWS = 100;

   private final SequencedMap<ParameterKey, Integer> counts = new LinkedHashMap<>();
   private final HiddenParameters hidden;

   ParameterTally(HiddenParameters hidden) {
      this.hidden = hidden;
   }

   void add(OperationKey operation, ParameterSpecs declared, QueryNames names, CoverageOmissions omissions) {
      omissions.add(CoverageOmission.QUERY_NAME, names.unread());
      names.names().stream().filter(name -> declared.schema(name).isEmpty()).map(QueryNames::parameter)
            .filter(name -> declared.schema(name).isEmpty()).distinct()
            .forEach(name -> count(new ParameterKey(operation, name), omissions));
   }

   private void count(ParameterKey key, CoverageOmissions omissions) {
      if (withheld(key.name())) {
         omissions.add(CoverageOmission.WITHHELD_PARAMETER, 1);
         return;
      }
      if (counts.containsKey(key) || counts.size() < ROWS) {
         counts.merge(key, 1, Integer::sum);
         return;
      }
      omissions.add(CoverageOmission.PARAMETER, 1);
   }

   private boolean withheld(String name) {
      return hidden.hides(name) || !ObservedName.listable(name);
   }

   /** Each parameter kept, with the calls of its operation. */
   List<UndocumentedParameter> parameters(Map<OperationKey, Integer> calls) {
      return counts.entrySet().stream().map(entry -> new UndocumentedParameter(entry.getKey(),
            new Presence(entry.getValue(), calls.get(entry.getKey().operation())))).toList();
   }
}
