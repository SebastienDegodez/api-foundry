package io.github.qa.foundry.app;

import io.github.qa.foundry.application.design.command.GenerateExamplesHandler;
import io.github.qa.foundry.application.design.port.AlgorithmDeclarations;
import io.github.qa.foundry.application.design.port.ApiExamplesWriter;
import io.github.qa.foundry.application.design.port.ContractReader;
import io.github.qa.foundry.application.design.query.InspectContractHandler;
import io.github.qa.foundry.application.design.query.LoadAlgorithmCatalog;
import io.github.qa.foundry.application.design.query.LoadAlgorithmCatalogHandler;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.proposal.command.AcceptItemHandler;
import io.github.qa.foundry.application.proposal.command.ApproveProposalHandler;
import io.github.qa.foundry.application.proposal.port.ArchiveWriter;
import io.github.qa.foundry.application.proposal.port.PullRequestLanguages;
import io.github.qa.foundry.application.proposal.port.UnitOfWork;
import io.github.qa.foundry.application.proposal.query.DownloadExamplesArchiveHandler;
import io.github.qa.foundry.application.proposal.query.PreparePullRequestDescriptionHandler;
import io.github.qa.foundry.application.proposal.query.RetrieveProposalHandler;
import io.github.qa.foundry.app.shared.Messages;
import io.github.qa.foundry.domain.design.AlgorithmCatalog;
import io.github.qa.foundry.domain.design.DuplicateAlgorithm;
import io.github.qa.foundry.domain.proposal.ProposalRepository;
import io.github.qa.foundry.domain.shared.Language;
import io.github.qa.foundry.infrastructure.archive.ZipArchiveWriter;
import io.github.qa.foundry.infrastructure.openapi.SwaggerContractReader;
import io.github.qa.foundry.infrastructure.persistence.proposal.InMemoryProposalStore;
import io.github.qa.foundry.infrastructure.persistence.proposal.RepositoryUnitOfWork;
import io.github.qa.foundry.infrastructure.plugin.ServiceLoaderAlgorithmDeclarations;
import io.github.qa.foundry.infrastructure.teamspace.ConfiguredPullRequestLanguages;
import io.github.qa.foundry.infrastructure.yaml.YamlApiExamplesWriter;
import io.quarkus.runtime.Startup;
import jakarta.enterprise.inject.Produces;
import jakarta.inject.Singleton;
import java.util.List;
import org.eclipse.microprofile.config.inject.ConfigProperty;

/**
 * Composition root of the Quarkus application: wires the use cases to the
 * adapters of foundry-infrastructure.
 */
@Singleton
public class FoundryApp {
   /**
    * The pull request language of the default team space until story #32 reads it
    * from {@code .foundry/config.yaml}.
    */
   @ConfigProperty(name = "foundry.pull-request.language", defaultValue = "en")
   String pullRequestLanguage;

   @Produces
   @Singleton
   ContractReader contractReader() {
      return new SwaggerContractReader();
   }

   @Produces
   @Singleton
   ApiExamplesWriter apiExamplesWriter() {
      return new YamlApiExamplesWriter();
   }

   @Produces
   @Singleton
   ArchiveWriter archiveWriter() {
      return new ZipArchiveWriter();
   }

   @Produces
   @Singleton
   ProposalRepository proposalRepository() {
      return new InMemoryProposalStore();
   }

   @Produces
   @Singleton
   UnitOfWork unitOfWork(ProposalRepository proposals) {
      return new RepositoryUnitOfWork(proposals);
   }

   @Produces
   @Singleton
   InspectContractHandler inspectContract(ContractReader contractReader) {
      return new InspectContractHandler(contractReader);
   }

   @Produces
   @Singleton
   SubmitProposalHandler submitProposal(UnitOfWork unitOfWork) {
      return new SubmitProposalHandler(unitOfWork);
   }

   @Produces
   @Singleton
   GenerateExamplesHandler generateExamples(ContractReader contractReader, ApiExamplesWriter apiExamplesWriter,
         SubmitProposalHandler submitProposal, AlgorithmCatalog catalog) {
      return new GenerateExamplesHandler(contractReader, apiExamplesWriter, submitProposal, catalog);
   }

   @Produces
   @Singleton
   AlgorithmDeclarations algorithmDeclarations() {
      return new ServiceLoaderAlgorithmDeclarations();
   }

   /**
    * The algorithm catalogue, loaded when Foundry starts; two algorithms with the
    * same identifier and version stop the start with a message naming both sources
    * (PRD §8).
    */
   @Produces
   @Singleton
   @Startup
   AlgorithmCatalog algorithmCatalog(AlgorithmDeclarations declarations) {
      try {
         return new LoadAlgorithmCatalogHandler(declarations).handle(new LoadAlgorithmCatalog());
      } catch (DuplicateAlgorithm refusal) {
         throw new IllegalStateException(Messages.text(Language.ENGLISH, "DuplicateAlgorithm",
               refusal.algorithm().text(), refusal.firstSource().name(), refusal.secondSource().name()), refusal);
      }
   }

   @Produces
   @Singleton
   RetrieveProposalHandler retrieveProposal(ProposalRepository proposals) {
      return new RetrieveProposalHandler(proposals);
   }

   @Produces
   @Singleton
   AcceptItemHandler acceptItem(ProposalRepository proposals, UnitOfWork unitOfWork) {
      return new AcceptItemHandler(proposals, unitOfWork);
   }

   @Produces
   @Singleton
   ApproveProposalHandler approveProposal(ProposalRepository proposals, UnitOfWork unitOfWork) {
      return new ApproveProposalHandler(proposals, unitOfWork);
   }

   @Produces
   @Singleton
   DownloadExamplesArchiveHandler downloadExamplesArchive(ProposalRepository proposals, ArchiveWriter archiveWriter) {
      return new DownloadExamplesArchiveHandler(proposals, archiveWriter);
   }

   @Produces
   @Singleton
   PullRequestLanguages pullRequestLanguages() {
      return new ConfiguredPullRequestLanguages(Language.preferredAmong(List.of(pullRequestLanguage)));
   }

   @Produces
   @Singleton
   PreparePullRequestDescriptionHandler preparePullRequestDescription(ProposalRepository proposals,
         PullRequestLanguages languages) {
      return new PreparePullRequestDescriptionHandler(proposals, languages);
   }
}
