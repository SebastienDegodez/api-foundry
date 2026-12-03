package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.application.contract.api.ClassifyCompatibilityHandler;
import io.github.qa.foundry.application.contract.api.CorrectContractHandler;
import io.github.qa.foundry.application.proposal.port.ContractCorrectionWording;
import io.github.qa.foundry.application.proposal.port.ForgeRepositoryNotFound;
import io.github.qa.foundry.application.proposal.port.OpenedPullRequest;
import io.github.qa.foundry.application.proposal.port.PullRequestForge;
import io.github.qa.foundry.application.proposal.port.PullRequestLanguages;
import io.github.qa.foundry.application.proposal.query.ContractCorrections;
import io.github.qa.foundry.application.proposal.query.ContractCorrections.PreparedCorrection;
import io.github.qa.foundry.application.teamcontext.api.RepositoryAccess;
import io.github.qa.foundry.domain.proposal.DeliveryChecks;
import io.github.qa.foundry.domain.proposal.PullRequestDelivery;
import io.github.qa.foundry.domain.proposal.RevisedFile;
import io.github.qa.foundry.domain.shared.RepositoryBranch;

/**
 * Handles {@link OpenContractCorrectionPullRequest} (E1.9, E1.15, principle 1).
 * The contract is corrected again; one read in Microcks is refused
 * ({@link ContractNotInRepository}, E2.4), one without corrected finding too
 * ({@link ContractCorrectionEmpty}). The base is the repository and branch the
 * contract was read from, which an administrator bound to the team space; one
 * its settings do not allow is refused as one the forge does not reach
 * ({@code ForgeRepositoryNotFound}, §11 Isolation). Then the forge opens the
 * pull request of the one corrected file, on a base that must still hold the
 * contract as Foundry read it, and only once the checks of E1.10 find no
 * failure in the corrected contract and the pull request text
 * ({@code DeliveryBlocked}, P-I5), the checks the preview showed. Foundry
 * remembers nothing: the pull request is the record of the correction.
 */
public final class OpenContractCorrectionPullRequestHandler {
   private final ContractCorrections corrections;
   private final RepositoryAccess access;
   private final PullRequestForge forge;
   private final DeliveryChecks checks;

   public OpenContractCorrectionPullRequestHandler(CorrectContractHandler correct,
         ClassifyCompatibilityHandler classify, RepositoryAccess access, PullRequestLanguages languages,
         ContractCorrectionWording wording, PullRequestForge forge, DeliveryChecks checks) {
      this.corrections = new ContractCorrections(correct, classify, languages, wording);
      this.access = access;
      this.forge = forge;
      this.checks = checks;
   }

   public OpenedPullRequest handle(OpenContractCorrectionPullRequest command) {
      PreparedCorrection prepared = corrections.prepare(command.teamSpaceId(), command.contract(), command.author());
      RepositoryBranch base = prepared.correction().branch()
            .orElseThrow(() -> new ContractNotInRepository(command.contract()));
      if (!access.allows(command.teamSpaceId(), base.repository())) {
         throw new ForgeRepositoryNotFound(base);
      }
      if (!ContractCorrections.digest(prepared.correction().revised()).equals(command.previewed())) {
         throw new ContractCorrectionOutdated(command.contract());
      }
      if (prepared.correction().corrected() == 0) {
         throw new ContractCorrectionEmpty(command.contract());
      }
      prepared.candidate().checkedWith(checks);
      return forge.open(PullRequestDelivery.of(base, new RevisedFile(prepared.path(), prepared.revision()),
            prepared.description()));
   }
}
