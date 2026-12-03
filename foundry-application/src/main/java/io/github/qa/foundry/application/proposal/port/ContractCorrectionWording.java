package io.github.qa.foundry.application.proposal.port;

import io.github.qa.foundry.application.contract.api.ContractCompatibility;
import io.github.qa.foundry.application.contract.api.ContractCorrection;
import io.github.qa.foundry.domain.shared.Language;

/**
 * Port of the words of the pull request of a contract correction in a language
 * (E1.9, E1.21): the entry point owns the message files.
 */
public interface ContractCorrectionWording {
   /** « foundry: correct openapi.yaml after its audit ». */
   String title(Language language, String path);

   /**
    * Each change explained finding by finding (its line, the rule's message, the
    * rule and its version, what changed), then the findings left as they are and
    * why, then the compatibility of the corrected contract and its suggested
    * version (E1.14), then who asked for it.
    */
   String body(Language language, String author, ContractCorrection correction, ContractCompatibility compatibility);
}
