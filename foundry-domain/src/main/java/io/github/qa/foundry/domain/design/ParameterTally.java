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
 * counted. A name that carries a credential, is longer than
 * {@value #LONGEST_NAME} characters or reads as a value ({@link ValueLikeName})
 * is never kept: it is counted withheld (§11 Données).
 */
final class ParameterTally {
   static final int ROWS = 100;
   static final int LONGEST_NAME = 128;

   private final SequencedMap<ParameterKey, Integer> counts = new LinkedHashMap<>();
   private final HiddenParameters hidden;

   ParameterTally(HiddenParameters hidden) {
      this.hidden = hidden;
   }

   void add(OperationKey operation, ParameterSpecs declared, QueryNames names, CoverageOmissions omissions) {
      omissions.add(CoverageOmission.QUERY_NAME, names.unread());
      names.names().stream().filter(name -> !declared.declares(name))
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
      return hidden.hides(name) || name.length() > LONGEST_NAME || ValueLikeName.reads(name);
   }

   /** Each parameter kept, with the calls of its operation. */
   List<UndocumentedParameter> parameters(Map<OperationKey, Integer> calls) {
      return counts.entrySet().stream().map(entry -> new UndocumentedParameter(entry.getKey(),
            new Presence(entry.getValue(), calls.get(entry.getKey().operation())))).toList();
   }
}
