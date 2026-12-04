package io.github.qa.foundry.domain.design;

/**
 * {@code traffic.dedup v1} on one contract (E2.16, PRD §8): each call that
 * matched an operation is read against the fields the contract declares for
 * that operation and its response status, and counted in its class; the first
 * call of a class gives its candidate. One pass, one lookup per call.
 */
final class TrafficDeduplication {
   private final RestContract contract;
   private final ObservedCases cases;

   TrafficDeduplication(RestContract contract) {
      this.contract = contract;
      this.cases = new ObservedCases();
   }

   void observe(ObservedCall call, OperationMatch match) {
      CaseReading reading = contract.operation(match.operation())
            .map(operation -> operation.observedFields(call.status())).orElseGet(ObservedFields::none)
            .read(match.operation(), call.responseShape(), call.values(match));
      cases.count(reading.key(), name -> call.candidate(match, name, reading.outside()));
   }

   ObservedCases cases() {
      return cases;
   }
}
