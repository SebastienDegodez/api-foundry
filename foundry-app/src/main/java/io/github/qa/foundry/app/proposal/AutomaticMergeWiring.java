package io.github.qa.foundry.app.proposal;

import io.github.qa.foundry.application.proposal.command.MergeAutomaticallyHandler;
import io.github.qa.foundry.application.proposal.command.MergeEligibility;
import io.github.qa.foundry.application.proposal.port.AutomaticMerges;
import io.github.qa.foundry.application.proposal.port.DecisionClock;
import io.github.qa.foundry.application.proposal.port.DecisionJournal;
import io.github.qa.foundry.application.proposal.port.PullRequestMerges;
import io.github.qa.foundry.application.proposal.port.TeamAcceptanceRules;
import io.github.qa.foundry.application.proposal.query.DeliveryGate;
import io.github.qa.foundry.application.proposal.query.RetrieveAutomaticMergeHandler;
import io.github.qa.foundry.application.teamcontext.api.IdentifyRepositoryOwnerHandler;
import io.github.qa.foundry.application.teamcontext.api.RepositoryAccess;
import io.github.qa.foundry.domain.proposal.ProposalRepository;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.infrastructure.azuredevops.AzureDevOpsAccess;
import io.github.qa.foundry.infrastructure.forge.ForgeMergeRoutes;
import io.github.qa.foundry.infrastructure.github.GitHubAccess;
import io.github.qa.foundry.infrastructure.persistence.proposal.InMemoryAutomaticMerges;
import jakarta.enterprise.inject.Produces;
import jakarta.inject.Singleton;
import io.github.qa.foundry.application.proposal.command.ProposalLocks;
import java.time.Duration;
import org.eclipse.microprofile.config.inject.ConfigProperty;
import java.util.Map;

/**
 * Composition root of the automatic merge (E4.3, E1.13): the team's rule read
 * by Team context ({@code autoMerge: true} beside its rule of automatic
 * acceptance), its own repository by its settings and the administrator's
 * bindings, the checks of E1.10, each pull request read and merged by the
 * gateway of its forge, the merges kept in the replica's memory, whose retries
 * follow them.
 */
@Singleton
public class AutomaticMergeWiring {
   @Produces
   @Singleton
   AutomaticMerges automaticMerges() {
      return new InMemoryAutomaticMerges();
   }

   /** Each pull request is read and merged by the gateway of its forge. */
   @Produces
   @Singleton
   PullRequestMerges pullRequestMerges(GitHubAccess gitHub, AzureDevOpsAccess azureDevOps) {
      return new ForgeMergeRoutes(Map.of(Forge.GITHUB, gitHub.merges(), Forge.AZURE_DEVOPS, azureDevOps.merges()));
   }

   /**
    * One lock per proposal, shared by the automatic merge and the cancellation of
    * automatic acceptances.
    */
   @Produces
   @Singleton
   ProposalLocks proposalLocks() {
      return new ProposalLocks();
   }

   /**
    * A merge awaiting the forge longer than
    * {@code foundry.automatic-merge.max-age} (7 days by default) is given up.
    */
   @Produces
   @Singleton
   MergeAutomaticallyHandler mergeAutomatically(ProposalRepository proposals, AutomaticMerges merges,
         TeamAcceptanceRules rules, DeliveryGate gate, RepositoryAccess access, IdentifyRepositoryOwnerHandler owners,
         PullRequestMerges forge, DecisionJournal journal, DecisionClock clock, ProposalLocks locks,
         @ConfigProperty(name = "foundry.automatic-merge.max-age") Duration maximumAge) {
      return new MergeAutomaticallyHandler(proposals, merges, new MergeEligibility(rules, gate, access, owners), forge,
            journal, clock, locks, maximumAge);
   }

   @Produces
   @Singleton
   RetrieveAutomaticMergeHandler retrieveAutomaticMerge(ProposalRepository proposals, AutomaticMerges merges,
         TeamAcceptanceRules rules) {
      return new RetrieveAutomaticMergeHandler(proposals, merges, rules);
   }
}
