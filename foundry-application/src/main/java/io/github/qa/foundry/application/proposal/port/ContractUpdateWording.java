package io.github.qa.foundry.application.proposal.port;

import io.github.qa.foundry.application.contract.api.ContractCompatibility;
import io.github.qa.foundry.application.contract.api.ContractCorrection;
import io.github.qa.foundry.domain.shared.Language;

/**
 * Port of the words of the pull request of a contract updated to its traffic in
 * a language (E2.10, E2.13, E1.21): the entry point owns the message files.
 */
public interface ContractUpdateWording {
   /** « foundry: update order-api.yaml to its observed traffic ». */
   String title(Language language, String path);

   /**
    * Each change explained by the divergence that calls for it (its operation and
    * field, its rule, what changed), then the departures left as they are and why,
    * then the compatibility of the updated contract (E1.14), then who asked for
    * it.
    */
   String body(Language language, String author, ContractCorrection correction, ContractCompatibility compatibility);
}
