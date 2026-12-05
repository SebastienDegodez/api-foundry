package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.application.proposal.port.ForgeRepositoryNotFound;
import io.github.qa.foundry.application.proposal.port.OpenedPullRequest;
import io.github.qa.foundry.application.proposal.port.PullRequestForge;
import io.github.qa.foundry.application.proposal.query.ContractCorrections;
import io.github.qa.foundry.application.proposal.query.ContractCorrections.PreparedCorrection;
import io.github.qa.foundry.application.teamcontext.api.RepositoryAccess;
import io.github.qa.foundry.domain.proposal.ChangedContract;
import io.github.qa.foundry.domain.proposal.ContractChange;
import io.github.qa.foundry.domain.proposal.DeliveryChecks;
import io.github.qa.foundry.domain.proposal.PullRequestDelivery;
import io.github.qa.foundry.domain.proposal.RevisedFile;
import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.domain.shared.RepositoryBranch;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Opens the pull request of a prepared correction, after an audit or to the
 * traffic (E1.9, E1.15, E2.10, principle 1). A contract read in Microcks is
 * refused ({@link ContractNotInRepository}, E2.4); the base is the repository
 * and branch the contract was read from, which the team space must allow
 * ({@code ForgeRepositoryNotFound}, §11 Isolation); the corrected text must be
 * the one previewed, for that repository and branch
 * ({@link ContractCorrectionOutdated}) and change something
 * ({@link ContractCorrectionEmpty}); then the forge opens it, once the checks
 * of E1.10 find no failure ({@code DeliveryBlocked}, P-I5). Once opened, it is
 * journaled in the name of the person who opened it, so that the overview lists
 * it with the other deliveries (E1.13).
 */
final class CorrectionPullRequests {
   private final RepositoryAccess access;
   private final PullRequestForge forge;
   private final DeliveryChecks checks;
   private final ContractChangeTrace trace;

   CorrectionPullRequests(RepositoryAccess access, PullRequestForge forge, DeliveryChecks checks,
         ContractChangeTrace trace) {
      this.access = access;
      this.forge = forge;
      this.checks = checks;
      this.trace = trace;
   }

   OpenedPullRequest open(TeamSpaceId teamSpaceId, PreparedCorrection prepared, String previewed, Reviewer author,
         ContractChange kind) {
      String contract = prepared.correction().contract();
      RepositoryBranch base = prepared.correction().branch().orElseThrow(() -> new ContractNotInRepository(contract));
      if (!access.allows(teamSpaceId, base.repository())) {
         throw new ForgeRepositoryNotFound(base);
      }
      if (!ContractCorrections.digest(prepared).equals(previewed)) {
         throw new ContractCorrectionOutdated(contract);
      }
      if (prepared.correction().corrected() == 0) {
         throw new ContractCorrectionEmpty(contract);
      }
      prepared.candidate().checkedWith(checks);
      OpenedPullRequest opened = forge.open(PullRequestDelivery.of(base,
            new RevisedFile(prepared.path(), prepared.revision()), prepared.description()));
      trace.trace(teamSpaceId, author, new ChangedContract(kind, prepared.path()), opened);
      return opened;
   }
}
