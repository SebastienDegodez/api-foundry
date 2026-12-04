package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.SequencedMap;

/**
 * The calls of each operation of the contract that some call matched, and the
 * query parameters they carried that it does not declare (E2.18).
 */
final class DocumentedTally {
   static final int ROWS = 100;

   private final SequencedMap<OperationKey, Integer> calls = new LinkedHashMap<>();
   private final ParameterTally parameters;

   DocumentedTally(HiddenParameters hidden) {
      this.parameters = new ParameterTally(hidden);
   }

   void observe(ContractOperation operation, ObservedCall call, CoverageOmissions omissions) {
      calls.merge(operation.operation(), 1, Integer::sum);
      parameters.add(operation.operation(), operation.specification().request().parameters(),
            QueryNames.of(call.request().input().query()), omissions);
   }

   /**
    * The operations no call matched, in contract order, at most {@value #ROWS},
    * the others counted.
    */
   List<OperationKey> unobserved(List<OperationKey> operations, CoverageOmissions omissions) {
      List<OperationKey> unobserved = operations.stream().filter(operation -> !calls.containsKey(operation)).toList();
      omissions.add(CoverageOmission.UNOBSERVED, Math.max(0, unobserved.size() - ROWS));
      return unobserved.stream().limit(ROWS).toList();
   }

   /** The calls that matched an operation of the contract. */
   int calls() {
      return calls.values().stream().mapToInt(Integer::intValue).sum();
   }

   List<UndocumentedParameter> parameters() {
      return parameters.parameters(calls);
   }
}
