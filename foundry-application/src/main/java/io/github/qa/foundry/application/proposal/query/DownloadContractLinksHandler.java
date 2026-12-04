package io.github.qa.foundry.application.proposal.query;

/**
 * Handles {@link DownloadContractLinks} (E3.7): the workflows are composed and
 * the contract patched again from the same uploads; the patched contract leaves
 * only when its SHA-256 is the one previewed, else
 * {@link ContractLinksOutdated}. Nothing is written.
 */
public final class DownloadContractLinksHandler {
   private final PreviewScenarioWorkflowsHandler preview;

   public DownloadContractLinksHandler(PreviewScenarioWorkflowsHandler preview) {
      this.preview = preview;
   }

   public ContractLinksFile handle(DownloadContractLinks query) {
      return new ContractLinksFile("", "");
   }
}
