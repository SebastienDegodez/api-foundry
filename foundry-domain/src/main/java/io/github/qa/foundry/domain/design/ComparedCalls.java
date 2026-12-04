package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;

/**
 * The calls a contract may take, in arrival order, compared with it field by
 * field by the traffic table of {@code diff.classifier v1} (E2.9, E2.11): each
 * call matched to an operation as {@code traffic.dedup v1} matches it and read
 * once against it. A call that matches no operation is no divergence; an
 * operation no call reached is never listed (E2.10). Pure and deterministic.
 */
public final class ComparedCalls {
   private final List<ComparedCall> calls;

   public ComparedCalls(List<ComparedCall> calls) {
      this.calls = List.copyOf(calls);
   }

   /**
    * The divergences of the contract, a path a person kept fixed matching only an
    * operation of that exact path (E2.12).
    */
   public ContractDivergences compare(RestContract contract, PathDecisions decisions) {
      OperationTemplates templates = new OperationTemplates(contract.operationKeys());
      Map<OperationKey, OperationComparison> byOperation = new HashMap<>();
      calls.forEach(call -> templates.match(call.call().target(), decisions)
            .ifPresent(match -> comparison(contract, match.operation(), byOperation)
                  .ifPresent(comparison -> comparison.compare(call, match))));
      return new ContractDivergences(contract.operationKeys().stream().map(byOperation::get)
            .filter(comparison -> comparison != null && comparison.tally().diverges())
            .map(OperationComparison::divergent).toList());
   }

   private static Optional<OperationComparison> comparison(RestContract contract, OperationKey key,
         Map<OperationKey, OperationComparison> byOperation) {
      return Optional.ofNullable(byOperation.get(key)).or(() -> contract.operation(key).map(operation -> {
         OperationComparison comparison = new OperationComparison(operation);
         byOperation.put(key, comparison);
         return comparison;
      }));
   }
}
