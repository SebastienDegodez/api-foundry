package io.github.qa.foundry.application.contract.port;

import io.github.qa.foundry.domain.contract.ContractEdit;
import java.util.List;

/**
 * What the {@link ContractEditor} made of a contract (E1.15): the revised text
 * and the edits it could not apply.
 */
public record EditedContract(String revised, List<ContractEdit> refused) {
   public EditedContract {
      refused = List.copyOf(refused);
   }
}
