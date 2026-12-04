package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.contract.api.ClassifyCompatibilityHandler;
import io.github.qa.foundry.application.contract.api.UpdateContractToTraffic;
import io.github.qa.foundry.application.contract.api.UpdateContractToTrafficHandler;
import io.github.qa.foundry.application.proposal.port.ContractUpdateWording;
import io.github.qa.foundry.application.proposal.port.PullRequestLanguages;
import io.github.qa.foundry.application.teamcontext.api.RepositoryAccess;
import io.github.qa.foundry.domain.proposal.DeliveryChecks;
import io.github.qa.foundry.domain.proposal.PullRequestText;

/**
 * Handles {@link PreviewContractUpdate} (E2.10, E2.13): the contract correction
 * flow with the update to the traffic in place of the audit. Contract
 * governance updates the contract ({@code UpdateContractToTraffic}); its
 * preview is that of any correction: file, diff, why each change, title and
 * body in the team space's language, compatibility (E1.14), checks of E1.10,
 * and whether it can be delivered, only onto the repository it was read from
 * (E2.4). Nothing is written.
 */
public final class PreviewContractUpdateHandler {
   private final UpdateContractToTrafficHandler update;
   private final ContractUpdateWording wording;
   private final ContractCorrections corrections;
   private final CorrectionPreviews previews;

   public PreviewContractUpdateHandler(UpdateContractToTrafficHandler update, ClassifyCompatibilityHandler classify,
         RepositoryAccess access, PullRequestLanguages languages, ContractUpdateWording wording,
         DeliveryChecks checks) {
      this.update = update;
      this.wording = wording;
      this.corrections = new ContractCorrections(classify, languages);
      this.previews = new CorrectionPreviews(access, checks);
   }

   public ContractCorrectionPreview handle(PreviewContractUpdate query) {
      return previews.preview(query.teamSpaceId(),
            corrections.prepared(query.teamSpaceId(),
                  update.handle(new UpdateContractToTraffic(query.teamSpaceId(), query.api())),
                  (language, correction, compatibility) -> new PullRequestText(
                        wording.title(language, correction.path()),
                        wording.body(language, query.author().name(), correction, compatibility))));
   }
}
