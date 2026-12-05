package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.application.contract.api.ClassifyCompatibilityHandler;
import io.github.qa.foundry.application.contract.api.UpdateContractToTraffic;
import io.github.qa.foundry.application.contract.api.UpdateContractToTrafficHandler;
import io.github.qa.foundry.application.proposal.port.ContractUpdateWording;
import io.github.qa.foundry.application.proposal.port.OpenedPullRequest;
import io.github.qa.foundry.application.proposal.port.PullRequestForge;
import io.github.qa.foundry.application.proposal.port.PullRequestLanguages;
import io.github.qa.foundry.application.proposal.query.ContractCorrections;
import io.github.qa.foundry.application.teamcontext.api.RepositoryAccess;
import io.github.qa.foundry.domain.proposal.DeliveryChecks;
import io.github.qa.foundry.domain.proposal.PullRequestText;

/**
 * Handles {@link OpenContractUpdatePullRequest} (E2.10, E2.13, principle 1):
 * the contract is updated to its traffic again and opened as any contract
 * correction is: only onto the repository and branch it was read from, which
 * the team space allows (E2.4, §11 Isolation), only with the digest previewed
 * ({@code ContractCorrectionOutdated}), only when something changes
 * ({@code ContractCorrectionEmpty}), only once the checks of E1.10 find no
 * failure ({@code DeliveryBlocked}). A person opens it; Foundry never does by
 * itself.
 */
public final class OpenContractUpdatePullRequestHandler {
   private final UpdateContractToTrafficHandler update;
   private final ContractUpdateWording wording;
   private final ContractCorrections corrections;
   private final CorrectionPullRequests pullRequests;

   public OpenContractUpdatePullRequestHandler(UpdateContractToTrafficHandler update,
         ClassifyCompatibilityHandler classify, RepositoryAccess access, PullRequestLanguages languages,
         ContractUpdateWording wording, PullRequestForge forge, DeliveryChecks checks) {
      this(update, classify, access, languages, wording, forge, checks, PullRequestTrace.untraced());
   }

   public OpenContractUpdatePullRequestHandler(UpdateContractToTrafficHandler update,
         ClassifyCompatibilityHandler classify, RepositoryAccess access, PullRequestLanguages languages,
         ContractUpdateWording wording, PullRequestForge forge, DeliveryChecks checks, PullRequestTrace trace) {
      this.update = update;
      this.wording = wording;
      this.corrections = new ContractCorrections(classify, languages);
      this.pullRequests = new CorrectionPullRequests(access, forge, checks, trace);
   }

   public OpenedPullRequest handle(OpenContractUpdatePullRequest command) {
      return pullRequests.open(command.teamSpaceId(), corrections.prepared(command.teamSpaceId(),
            update.handle(new UpdateContractToTraffic(command.teamSpaceId(), command.api())),
            (language, correction, compatibility) -> new PullRequestText(wording.title(language, correction.path()),
                  wording.body(language, command.author().name(), correction, compatibility))),
            command.previewed(), command.author(), "contract update");
   }
}
