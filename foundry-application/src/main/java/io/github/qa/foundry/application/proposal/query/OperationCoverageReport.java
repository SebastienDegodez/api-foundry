package io.github.qa.foundry.application.proposal.query;

import java.util.List;
import java.util.function.Predicate;

/**
 * Read model of {@link ReportOperationCoverage}: the coverage of each operation
 * of the contract, in its order, how many have a nominal example and an error
 * example (E1.6), and how many each technique covers (E5.2).
 */
public record OperationCoverageReport(List<OperationCoverage> operations) {
   public OperationCoverageReport {
      operations = List.copyOf(operations);
   }

   /** How many operations the contract has. */
   public int operationCount() {
      return operations.size();
   }

   /** How many operations have a nominal example. */
   public int withNominal() {
      return count(OperationCoverage::hasNominal);
   }

   /** How many operations have an example of a declared error response. */
   public int withError() {
      return count(OperationCoverage::hasError);
   }

   /** How many operations an item of that technique covers (E5.2). */
   public int coveredBy(TechniqueCode technique) {
      return count(operation -> operation.techniques().contains(technique));
   }

   private int count(Predicate<OperationCoverage> covered) {
      return (int) operations.stream().filter(covered).count();
   }
}
