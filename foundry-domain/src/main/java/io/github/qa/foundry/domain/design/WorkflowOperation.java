package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.List;
import java.util.Optional;

/**
 * One operation of the contract, by its key ({@code GET /orders/{orderId}}),
 * and what a workflow step needs of it.
 */
public record WorkflowOperation(OperationKey key, OperationFacts facts) {
   Optional<String> identifier() {
      return facts.address().identifier();
   }

   List<DeclaredParameter> parameters() {
      return facts.address().parameters().parameters();
   }

   Optional<SuccessStatus> success() {
      return facts.behaviour().answer().success();
   }

   List<EnumeratedField> fields() {
      return facts.behaviour().answer().terms().fields().fields();
   }

   List<ContractLink> links() {
      return facts.behaviour().answer().terms().links().links();
   }

   List<NamedExample> examples() {
      return facts.behaviour().examples().examples();
   }

   /** Whether a link of another operation leads here. */
   boolean targetedBy(ContractLink link) {
      return link.target().identifier().filter(target -> identifier().filter(target::equals).isPresent()).isPresent()
            || link.target().operation().filter(key::equals).isPresent();
   }
}
