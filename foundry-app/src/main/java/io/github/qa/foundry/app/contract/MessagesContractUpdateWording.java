package io.github.qa.foundry.app.contract;

import io.github.qa.foundry.application.contract.api.ContractCompatibility;
import io.github.qa.foundry.application.contract.api.ContractCorrection;
import io.github.qa.foundry.application.proposal.port.ContractUpdateWording;
import io.github.qa.foundry.domain.shared.Language;

/**
 * The words of the pull request that updates a contract to its traffic, read
 * from the message file of the team space's language (E2.10, E2.13, E1.21).
 */
final class MessagesContractUpdateWording implements ContractUpdateWording {
   @Override
   public String title(Language language, String path) {
      return "";
   }

   @Override
   public String body(Language language, String author, ContractCorrection correction,
         ContractCompatibility compatibility) {
      return "";
   }
}
