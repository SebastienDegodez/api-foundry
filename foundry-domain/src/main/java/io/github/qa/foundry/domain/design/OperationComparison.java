package io.github.qa.foundry.domain.design;

/**
 * The comparison of one operation with the calls that reached it, each read
 * once (E2.9): a call whose body is too large or malformed is counted unread,
 * what it shows besides that body kept; a call whose reading fails otherwise is
 * counted unread, never failing the list (§11 Données).
 */
final class OperationComparison {
   private final ContractOperation operation;
   private final OperationTally tally = new OperationTally();

   OperationComparison(ContractOperation operation) {
      this.operation = operation;
   }

   void compare(ComparedCall call, OperationMatch match) {
      tally.observe();
      try {
         tally.keep(new CallComparison(operation.specification(), match).compare(call.call(), call.trail()),
               call.trail().trace());
      } catch (RuntimeException unreadable) {
         tally.unread();
      }
   }

   OperationTally tally() {
      return tally;
   }

   DivergentOperation divergent() {
      return new DivergentOperation(operation.operation(), tally);
   }
}
