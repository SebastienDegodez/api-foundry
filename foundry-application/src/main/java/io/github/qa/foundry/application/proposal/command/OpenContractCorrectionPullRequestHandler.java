package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.application.contract.api.ClassifyCompatibilityHandler;
import io.github.qa.foundry.application.contract.api.CorrectContract;
import io.github.qa.foundry.application.contract.api.CorrectContractHandler;
import io.github.qa.foundry.application.proposal.port.ContractCorrectionWording;
import io.github.qa.foundry.application.proposal.port.OpenedPullRequest;
import io.github.qa.foundry.application.proposal.port.PullRequestForge;
import io.github.qa.foundry.application.proposal.port.PullRequestLanguages;
import io.github.qa.foundry.application.proposal.query.ContractCorrections;
import io.github.qa.foundry.application.teamcontext.api.RepositoryAccess;
import io.github.qa.foundry.domain.proposal.DeliveryChecks;
import io.github.qa.foundry.domain.proposal.PullRequestText;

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
 * ({@code DeliveryBlocked}, P-I5), the checks the preview showed. Once opened
 * it is journaled in the name of its author, so that the overview lists it
 * (E1.13).
 */
public final class OpenContractCorrectionPullRequestHandler {
   private final CorrectContractHandler correct;
   private final ContractCorrectionWording wording;
   private final ContractCorrections corrections;
   private final CorrectionPullRequests pullRequests;

   public OpenContractCorrectionPullRequestHandler(CorrectContractHandler correct,
         ClassifyCompatibilityHandler classify, RepositoryAccess access, PullRequestLanguages languages,
         ContractCorrectionWording wording, PullRequestForge forge, DeliveryChecks checks) {
      this(correct, classify, access, languages, wording, forge, checks, PullRequestTrace.untraced());
   }

   public OpenContractCorrectionPullRequestHandler(CorrectContractHandler correct,
         ClassifyCompatibilityHandler classify, RepositoryAccess access, PullRequestLanguages languages,
         ContractCorrectionWording wording, PullRequestForge forge, DeliveryChecks checks, PullRequestTrace trace) {
      this.correct = correct;
      this.wording = wording;
      this.corrections = new ContractCorrections(classify, languages);
      this.pullRequests = new CorrectionPullRequests(access, forge, checks, trace);
   }

   public OpenedPullRequest handle(OpenContractCorrectionPullRequest command) {
      return pullRequests.open(command.teamSpaceId(), corrections.prepared(command.teamSpaceId(),
            correct.handle(new CorrectContract(command.teamSpaceId(), command.contract())),
            (language, correction, compatibility) -> new PullRequestText(wording.title(language, correction.path()),
                  wording.body(language, command.author().name(), correction, compatibility))),
            command.previewed(), command.author(), "contract correction");
   }
}
