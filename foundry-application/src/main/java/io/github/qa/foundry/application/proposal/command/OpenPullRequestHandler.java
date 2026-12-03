package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.application.proposal.port.ForgeRepositoryNotFound;
import io.github.qa.foundry.application.proposal.port.OpenedPullRequest;
import io.github.qa.foundry.application.proposal.port.PullRequestForge;
import io.github.qa.foundry.application.proposal.port.UnitOfWork;
import io.github.qa.foundry.application.proposal.query.DeliveryGate;
import io.github.qa.foundry.application.teamcontext.api.IdentifyRepositoryOwner;
import io.github.qa.foundry.application.teamcontext.api.IdentifyRepositoryOwnerHandler;
import io.github.qa.foundry.application.teamcontext.api.RepositoryAccess;
import io.github.qa.foundry.domain.proposal.ApprovedSnapshot;
import io.github.qa.foundry.domain.proposal.Proposal;
import io.github.qa.foundry.domain.proposal.ProposalNotFound;
import io.github.qa.foundry.domain.proposal.ProposalRepository;
import io.github.qa.foundry.domain.proposal.PullRequestDelivery;
import io.github.qa.foundry.domain.shared.RepositoryName;
import java.util.Optional;

/**
 * Handles {@link OpenPullRequest} (E1.5, P-I7). A base repository the team
 * space's settings do not allow is refused first, as one the forge does not
 * reach ({@code ForgeRepositoryNotFound}), so the answer never tells whether
 * another team's repository exists and nothing is approved (§11 Isolation). A
 * repository an administrator bound to another team is refused next, with
 * {@code RepositoryOwnedByAnotherTeam}, whatever the team's own settings list
 * (API ownership rule): only its team opens pull requests onto it. Then the
 * proposal is approved through the delivery gate when nobody approved it yet
 * (refused while an item awaits a decision or a check fails, before the forge
 * is asked) and committed; then the forge opens the pull request of the
 * approved snapshot onto the base branch, from the proposal's own branch. A
 * refusal of the forge leaves the approval as it is.
 */
public final class OpenPullRequestHandler {
   private final ProposalRepository proposals;
   private final UnitOfWork unitOfWork;
   private final DeliveryGate gate;
   private final PullRequestForge forge;
   private final RepositoryAccess access;
   private final IdentifyRepositoryOwnerHandler owners;

   public OpenPullRequestHandler(ProposalRepository proposals, UnitOfWork unitOfWork, DeliveryGate gate,
         PullRequestForge forge, RepositoryAccess access, IdentifyRepositoryOwnerHandler owners) {
      this.proposals = proposals;
      this.unitOfWork = unitOfWork;
      this.gate = gate;
      this.forge = forge;
      this.access = access;
      this.owners = owners;
   }

   public OpenedPullRequest handle(OpenPullRequest command) {
      Proposal proposal = proposals.find(command.proposalId(), command.teamSpaceId())
            .orElseThrow(() -> new ProposalNotFound(command.proposalId()));
      if (!access.allows(command.teamSpaceId(), command.base().repository())) {
         throw new ForgeRepositoryNotFound(command.base());
      }
      RepositoryName repository = command.base().repository();
      owners.handle(new IdentifyRepositoryOwner(Optional.of(repository))).requireChangeBy(command.teamSpaceId(),
            repository);
      ApprovedSnapshot snapshot = gate.approvedForDelivery(proposal, command.teamSpaceId());
      unitOfWork.commit(proposal);
      return forge.open(PullRequestDelivery.of(command.base(), command.proposalId(), snapshot));
   }
}
