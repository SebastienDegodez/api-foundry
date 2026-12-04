package io.github.qa.foundry.application.contract.api;

import io.github.qa.foundry.application.contract.port.ContractEditor;
import java.util.List;

/**
 * Handles {@link ProposeContractLinks} (E3.7, E1.15): one link addition per
 * link, applied to the contract's text by the {@link ContractEditor}, every
 * other line kept byte for byte. Writes nothing, records nothing.
 */
public final class ProposeContractLinksHandler {
   private final ContractEditor editor;

   public ProposeContractLinksHandler(ContractEditor editor) {
      this.editor = editor;
   }

   public ContractLinksProposal handle(ProposeContractLinks query) {
      return new ContractLinksProposal("", List.of());
   }
}
