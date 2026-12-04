package io.github.qa.foundry.domain.design;

import java.util.List;

/**
 * The calls a team space observed, in arrival order (E2.3).
 */
public final class ObservedCalls {
   /**
    * The most classes, hence candidates, one contract receives, the first to
    * appear: a review stays readable and the classes kept stay bounded whatever
    * the traffic (E2.16).
    */
   public static final int CANDIDATE_LIMIT = 100;

   private final List<ObservedCall> calls;

   public ObservedCalls(List<ObservedCall> calls) {
      this.calls = List.copyOf(calls);
   }

   /**
    * The classes of the calls that match one of the contract's operations, by
    * {@code traffic.dedup v1}: one candidate example per class, attached to its
    * operation, in the order the classes appear, at most
    * {@value #CANDIDATE_LIMIT}, each with the calls it stands for; a call that
    * matches none is in none (E2.3, E2.16).
    */
   public ObservedCases casesFor(RestContract contract) {
      return casesFor(contract, new PathDecisions(List.of()));
   }

   /**
    * The classes of the calls that match the contract, as above, a path a person
    * kept fixed matching only an operation of that exact path (E2.12).
    */
   public ObservedCases casesFor(RestContract contract, PathDecisions decisions) {
      OperationTemplates templates = new OperationTemplates(contract.operationKeys());
      TrafficDeduplication deduplication = new TrafficDeduplication(contract);
      calls.forEach(
            call -> templates.match(call.target(), decisions).ifPresent(match -> deduplication.observe(call, match)));
      return deduplication.cases();
   }
}
