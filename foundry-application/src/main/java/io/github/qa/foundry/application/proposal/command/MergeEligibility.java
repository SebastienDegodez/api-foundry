package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.application.proposal.port.TeamAcceptanceRules;
import io.github.qa.foundry.application.proposal.query.DeliveryGate;
import io.github.qa.foundry.application.teamcontext.api.IdentifyRepositoryOwner;
import io.github.qa.foundry.application.teamcontext.api.IdentifyRepositoryOwnerHandler;
import io.github.qa.foundry.application.teamcontext.api.RepositoryAccess;
import io.github.qa.foundry.domain.proposal.CheckOutcome;
import io.github.qa.foundry.domain.proposal.MergeStopCause;
import io.github.qa.foundry.domain.proposal.Proposal;
import io.github.qa.foundry.domain.shared.ApiOwner;
import io.github.qa.foundry.domain.shared.RepositoryName;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.Optional;

/**
 * What keeps the pull request of a proposal from an automatic merge now (E4.3,
 * E1.13, §11 Isolation), deny by default and read again on every question: the
 * team allows it ({@code autoMerge: true} while its rule of automatic
 * acceptance exists), the base repository is the team's own (its settings allow
 * it and an administrator bound it to that team alone: a common repository, or
 * one bound to other teams too, never is), the proposal qualifies (approved,
 * every item accepted by the rule, no note), and the checks of E1.10 all pass
 * on what it lets out, the secret check included.
 */
public final class MergeEligibility {
   private final TeamAcceptanceRules rules;
   private final DeliveryGate gate;
   private final RepositoryAccess access;
   private final IdentifyRepositoryOwnerHandler owners;

   public MergeEligibility(TeamAcceptanceRules rules, DeliveryGate gate, RepositoryAccess access,
         IdentifyRepositoryOwnerHandler owners) {
      this.rules = rules;
      this.gate = gate;
      this.access = access;
      this.owners = owners;
   }

   /** The first thing that keeps it from a merge; nothing when it qualifies. */
   public Optional<MergeStopCause> holdOf(Proposal proposal, TeamSpaceId teamSpace, RepositoryName repository) {
      if (!rules.of(teamSpace).allowsMerge()) {
         return Optional.of(MergeStopCause.RULE_OFF);
      }
      return repositoryHold(teamSpace, repository).or(proposal::automaticMergeHold)
            .or(() -> checksHold(proposal, teamSpace));
   }

   /**
    * Not the team's own repository: its settings do not allow it, or no
    * administrator bound it to the team; bound to other teams too: shared.
    */
   private Optional<MergeStopCause> repositoryHold(TeamSpaceId teamSpace, RepositoryName repository) {
      ApiOwner owner = owners.handle(new IdentifyRepositoryOwner(Optional.of(repository)));
      if (!access.allows(teamSpace, repository) || owner.isCommon() || !owner.admits(teamSpace)) {
         return Optional.of(MergeStopCause.NOT_TEAM_REPOSITORY);
      }
      return Optional.of(MergeStopCause.SHARED_REPOSITORY).filter(cause -> !owner.isSolely(teamSpace));
   }

   private Optional<MergeStopCause> checksHold(Proposal proposal, TeamSpaceId teamSpace) {
      boolean passed = gate.check(proposal, teamSpace).results().stream()
            .allMatch(result -> result.outcome() == CheckOutcome.PASSED);
      return Optional.of(MergeStopCause.CHECK_FAILED).filter(cause -> !passed);
   }
}
