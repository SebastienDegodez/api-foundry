package io.github.qa.foundry.app.contract;

import io.github.qa.foundry.application.contract.api.ClassifyCompatibilityHandler;
import io.github.qa.foundry.application.contract.api.UpdateContractToTrafficHandler;
import io.github.qa.foundry.application.contract.port.ContractEditor;
import io.github.qa.foundry.application.design.api.RetrieveContractDeparturesHandler;
import io.github.qa.foundry.application.design.api.RetrieveTeamContractHandler;
import io.github.qa.foundry.application.proposal.command.OpenContractUpdatePullRequestHandler;
import io.github.qa.foundry.application.proposal.command.ContractChangeTrace;
import io.github.qa.foundry.application.proposal.port.DecisionClock;
import io.github.qa.foundry.application.proposal.port.ContractChangeJournal;
import io.github.qa.foundry.application.proposal.port.PullRequestForge;
import io.github.qa.foundry.application.proposal.port.PullRequestLanguages;
import io.github.qa.foundry.application.proposal.query.PreviewContractUpdateHandler;
import io.github.qa.foundry.application.teamcontext.api.RepositoryAccess;
import io.github.qa.foundry.domain.proposal.DeliveryChecks;
import jakarta.enterprise.inject.Produces;
import jakarta.inject.Singleton;

/**
 * Composition root of the update of a contract to its traffic (E2.10, E2.13):
 * Contract governance's {@code UpdateContractToTraffic} wired to Test design's
 * departures of a contract from its traffic, the contract as its source holds
 * it and the YAML editor; Proposal and decision's preview and pull request
 * wired as the contract correction's are, with the words of an update.
 */
@Singleton
public class ContractUpdateWiring {
   @Produces
   @Singleton
   UpdateContractToTrafficHandler updateContractToTraffic(RetrieveContractDeparturesHandler departures,
         RetrieveTeamContractHandler contracts, ContractEditor editor) {
      return new UpdateContractToTrafficHandler(departures, contracts, editor);
   }

   @Produces
   @Singleton
   PreviewContractUpdateHandler previewContractUpdate(UpdateContractToTrafficHandler update,
         ClassifyCompatibilityHandler classify, RepositoryAccess access, PullRequestLanguages languages,
         DeliveryChecks checks) {
      return new PreviewContractUpdateHandler(update, classify, access, languages, new MessagesContractUpdateWording(),
            checks);
   }

   @Produces
   @Singleton
   OpenContractUpdatePullRequestHandler openContractUpdatePullRequest(UpdateContractToTrafficHandler update,
         ClassifyCompatibilityHandler classify, RepositoryAccess access, PullRequestLanguages languages,
         PullRequestForge forge, DeliveryChecks checks, ContractChangeJournal journal, DecisionClock clock) {
      return new OpenContractUpdatePullRequestHandler(update, classify, access, languages,
            new MessagesContractUpdateWording(), forge, checks, new ContractChangeTrace(journal, clock));
   }
}
