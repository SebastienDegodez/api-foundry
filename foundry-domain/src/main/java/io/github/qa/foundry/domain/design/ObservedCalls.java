package io.github.qa.foundry.domain.design;

import java.util.List;

/**
 * The calls a team space observed, in arrival order (E2.3).
 */
public final class ObservedCalls {
   /**
    * The most candidates one contract receives, the first in arrival order: a
    * review stays readable, and deduplication (E2.16) will make them fewer.
    */
   public static final int CANDIDATE_LIMIT = 100;

   private final List<ObservedCall> calls;

   public ObservedCalls(List<ObservedCall> calls) {
      this.calls = List.copyOf(calls);
   }

   /**
    * The candidate examples of the contract: one per call that matches one of its
    * operations, attached to that operation, in arrival order, at most
    * {@value #CANDIDATE_LIMIT}; a call that matches none gives none (E2.3).
    */
   public ExampleSet candidatesFor(RestContract contract) {
      return candidatesFor(contract, new PathDecisions(List.of()));
   }

   /**
    * The candidate examples of the contract, as above, a path a person kept fixed
    * matching only an operation of that exact path (E2.12).
    */
   public ExampleSet candidatesFor(RestContract contract, PathDecisions decisions) {
      OperationTemplates templates = new OperationTemplates(contract.operationKeys());
      CandidateNumbers numbers = new CandidateNumbers();
      return new ExampleSet(calls.stream()
            .flatMap(call -> templates.match(call.target(), decisions).stream()
                  .map(match -> call.candidate(match, numbers.next(match.operation()))))
            .limit(CANDIDATE_LIMIT).toList());
   }
}
