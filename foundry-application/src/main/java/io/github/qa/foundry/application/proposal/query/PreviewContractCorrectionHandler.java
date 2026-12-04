package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.contract.api.ClassifyCompatibilityHandler;
import io.github.qa.foundry.application.contract.api.CorrectContract;
import io.github.qa.foundry.application.contract.api.CorrectContractHandler;
import io.github.qa.foundry.application.proposal.port.ContractCorrectionWording;
import io.github.qa.foundry.application.proposal.port.PullRequestLanguages;
import io.github.qa.foundry.application.teamcontext.api.RepositoryAccess;
import io.github.qa.foundry.domain.proposal.DeliveryChecks;
import io.github.qa.foundry.domain.proposal.PullRequestText;

/**
 * Handles {@link PreviewContractCorrection} (E1.9, E1.15): the pull request the
 * corrected contract would open, its file, diff, why each change, title and
 * body, and whether it can be delivered: only a contract of the team's
 * repository that the team space allows, with at least one finding corrected
 * (E2.4, §11 Isolation); and its compatibility with the current contract, by
 * {@code diff.classifier v1} (E1.14); and the checks of E1.10 on what the pull
 * request would carry, the corrected contract and its title and body, as before
 * any delivery (PRD §19, Prévisualisation avant PR, zone 5). Nothing is
 * written.
 */
public final class PreviewContractCorrectionHandler {
   private final CorrectContractHandler correct;
   private final ContractCorrectionWording wording;
   private final ContractCorrections corrections;
   private final CorrectionPreviews previews;

   public PreviewContractCorrectionHandler(CorrectContractHandler correct, ClassifyCompatibilityHandler classify,
         RepositoryAccess access, PullRequestLanguages languages, ContractCorrectionWording wording,
         DeliveryChecks checks) {
      this.correct = correct;
      this.wording = wording;
      this.corrections = new ContractCorrections(classify, languages);
      this.previews = new CorrectionPreviews(access, checks);
   }

   public ContractCorrectionPreview handle(PreviewContractCorrection query) {
      return previews.preview(query.teamSpaceId(),
            corrections.prepared(query.teamSpaceId(),
                  correct.handle(new CorrectContract(query.teamSpaceId(), query.contract())),
                  (language, correction, compatibility) -> new PullRequestText(
                        wording.title(language, correction.path()),
                        wording.body(language, query.author().name(), correction, compatibility))));
   }
}
