package io.github.qa.foundry.domain.design;

import java.util.List;

/**
 * The calls a team space observed, in arrival order (E2.3).
 */
public final class ObservedCalls {
   private final List<ObservedCall> calls;

   public ObservedCalls(List<ObservedCall> calls) {
      this.calls = List.copyOf(calls);
   }

   /**
    * The candidate examples of the contract: one per call that matches one of its
    * operations, attached to that operation, in arrival order; a call that matches
    * none gives none (E2.3).
    */
   public ExampleSet candidatesFor(RestContract contract) {
      OperationTemplates templates = new OperationTemplates(contract.operationKeys());
      CandidateNumbers numbers = new CandidateNumbers();
      return new ExampleSet(calls.stream().flatMap(call -> templates.match(call.target()).stream()
            .map(match -> call.candidate(match, numbers.next(match.operation())))).toList());
   }
}
