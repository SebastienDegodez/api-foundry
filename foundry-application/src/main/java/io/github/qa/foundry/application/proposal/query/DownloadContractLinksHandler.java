package io.github.qa.foundry.application.proposal.query;

/**
 * Handles {@link DownloadContractLinks} (E3.7): the workflows are composed and
 * the contract patched again from the same uploads; the patched contract leaves
 * only when a link is still added and its SHA-256 is the one previewed, else
 * {@link ContractLinksOutdated}. Nothing is written.
 */
public final class DownloadContractLinksHandler {
   private final PreviewScenarioWorkflowsHandler preview;

   public DownloadContractLinksHandler(PreviewScenarioWorkflowsHandler preview) {
      this.preview = preview;
   }

   public ContractLinksFile handle(DownloadContractLinks query) {
      ContractLinksPatch patch = preview.patch(query.contract(),
            preview.workflows(query.teamSpaceId(), query.contract(), query.features()).deducedLinks());
      return new ContractLinksFile(query.contract().name(),
            patch.asPreviewed(query.contract().name(), query.previewed()));
   }
}
