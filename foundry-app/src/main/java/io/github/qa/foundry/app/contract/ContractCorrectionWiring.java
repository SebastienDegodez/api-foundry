package io.github.qa.foundry.app.contract;

import io.github.qa.foundry.application.design.api.ApiOwnership;
import io.github.qa.foundry.application.contract.api.ClassifyCompatibilityHandler;
import io.github.qa.foundry.application.contract.api.CorrectContractHandler;
import io.github.qa.foundry.application.contract.port.ContractEditor;
import io.github.qa.foundry.application.contract.port.ContractOutlines;
import io.github.qa.foundry.application.contract.query.RetrieveContractAuditHandler;
import io.github.qa.foundry.application.design.api.RetrieveTeamContractHandler;
import io.github.qa.foundry.application.design.port.MicrocksContracts;
import io.github.qa.foundry.application.design.port.RepositoryContracts;
import io.github.qa.foundry.application.proposal.command.OpenContractCorrectionPullRequestHandler;
import io.github.qa.foundry.application.proposal.command.ContractChangeTrace;
import io.github.qa.foundry.application.proposal.port.DecisionClock;
import io.github.qa.foundry.application.proposal.port.ContractChangeJournal;
import io.github.qa.foundry.application.proposal.port.PullRequestForge;
import io.github.qa.foundry.application.proposal.port.PullRequestLanguages;
import io.github.qa.foundry.application.proposal.query.PreviewContractCorrectionHandler;
import io.github.qa.foundry.application.teamcontext.api.RepositoryAccess;
import io.github.qa.foundry.application.teamcontext.api.RepositoryDeclaration;
import io.github.qa.foundry.application.teamcontext.api.RetrieveDeclaredContractFilesHandler;
import io.github.qa.foundry.application.teamcontext.port.TeamBindings;
import io.github.qa.foundry.application.teamcontext.port.TeamSetups;
import io.github.qa.foundry.domain.proposal.DeliveryChecks;
import io.github.qa.foundry.infrastructure.openapi.SwaggerContractShapes;
import io.github.qa.foundry.infrastructure.openapi.YamlContractEditor;
import jakarta.enterprise.inject.Produces;
import org.eclipse.microprofile.config.inject.ConfigProperty;
import jakarta.inject.Singleton;

/**
 * Composition root of the contract correction (E1.9, E1.15): Contract
 * governance's {@code ClassifyCompatibility} wired to the swagger-parser shape
 * reader (E1.14), its {@code CorrectContract} wired to the last audits, Test
 * design's {@code RetrieveTeamContract} (Microcks, then the team's repository
 * an administrator bound to it), the YAML outline reader and the YAML editor;
 * Proposal and decision's preview and pull request wired to the team space's
 * allowed repositories, its pull request language, the checks of E1.10 and the
 * forge.
 */
@Singleton
public class ContractCorrectionWiring {
   @Produces
   @Singleton
   ContractEditor contractEditor() {
      return new YamlContractEditor();
   }

   @Produces
   @Singleton
   RetrieveTeamContractHandler retrieveTeamContract(ApiOwnership ownership, MicrocksContracts microcks,
         TeamSetups setups, TeamBindings bindings, RepositoryContracts repositories) {
      return new RetrieveTeamContractHandler(ownership, microcks, new RetrieveDeclaredContractFilesHandler(setups),
            new RepositoryDeclaration(bindings), repositories);
   }

   @Produces
   @Singleton
   CorrectContractHandler correctContract(RetrieveContractAuditHandler audits, RetrieveTeamContractHandler contracts,
         ContractOutlines outlines, ContractEditor editor) {
      return new CorrectContractHandler(audits, contracts, outlines, editor);
   }

   @Produces
   @Singleton
   ClassifyCompatibilityHandler classifyCompatibility(
         @ConfigProperty(name = "foundry.compatibility.max-facts", defaultValue = "250000") long maxFacts) {
      return new ClassifyCompatibilityHandler(new SwaggerContractShapes(maxFacts));
   }

   @Produces
   @Singleton
   PreviewContractCorrectionHandler previewContractCorrection(CorrectContractHandler correct,
         ClassifyCompatibilityHandler classify, RepositoryAccess access, PullRequestLanguages languages,
         DeliveryChecks checks) {
      return new PreviewContractCorrectionHandler(correct, classify, access, languages,
            new MessagesContractCorrectionWording(), checks);
   }

   @Produces
   @Singleton
   OpenContractCorrectionPullRequestHandler openContractCorrectionPullRequest(CorrectContractHandler correct,
         ClassifyCompatibilityHandler classify, RepositoryAccess access, PullRequestLanguages languages,
         PullRequestForge forge, DeliveryChecks checks, ContractChangeJournal journal, DecisionClock clock) {
      return new OpenContractCorrectionPullRequestHandler(correct, classify, access, languages,
            new MessagesContractCorrectionWording(), forge, checks, new ContractChangeTrace(journal, clock));
   }
}
