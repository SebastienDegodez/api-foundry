package io.github.qa.foundry.application.proposal.query;

/**
 * The links proposed to a contract as the preview shows them, and the patched
 * contract the download gives (E3.7).
 */
record ContractLinksPatch(ContractLinksPreview preview, String revised) {
   /**
    * The patched contract, when it still adds a link and its SHA-256 is the one
    * previewed; else {@link ContractLinksOutdated}.
    */
   String asPreviewed(String contract, String previewed) {
      if (preview.links().isEmpty() || !preview.digest().equals(previewed)) {
         throw new ContractLinksOutdated(contract);
      }
      return revised;
   }
}
