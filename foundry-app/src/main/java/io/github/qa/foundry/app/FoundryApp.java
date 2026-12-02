package io.github.qa.foundry.app;

import io.github.qa.foundry.application.design.command.GenerateExamplesHandler;
import io.github.qa.foundry.application.design.port.ApiExamplesWriter;
import io.github.qa.foundry.application.design.port.ContractReader;
import io.github.qa.foundry.application.design.query.InspectContractHandler;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.proposal.command.AcceptItemHandler;
import io.github.qa.foundry.application.proposal.command.ApproveProposalHandler;
import io.github.qa.foundry.application.proposal.port.ArchiveWriter;
import io.github.qa.foundry.application.proposal.port.PullRequestLanguages;
import io.github.qa.foundry.application.proposal.port.UnitOfWork;
import io.github.qa.foundry.application.proposal.query.DownloadExamplesArchiveHandler;
import io.github.qa.foundry.application.proposal.query.PreparePullRequestDescriptionHandler;
import io.github.qa.foundry.application.proposal.query.RetrieveProposalHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGenerationSettingsHandler;
import io.github.qa.foundry.application.teamcontext.port.TeamFolder;
import io.github.qa.foundry.application.teamcontext.query.ListDictionariesHandler;
import io.github.qa.foundry.application.teamcontext.query.RetrieveTeamSettingsHandler;
import io.github.qa.foundry.domain.proposal.ProposalRepository;
import io.github.qa.foundry.domain.design.DrawSource;
import io.github.qa.foundry.infrastructure.archive.ZipArchiveWriter;
import io.github.qa.foundry.infrastructure.draws.DigestDrawSource;
import io.github.qa.foundry.infrastructure.filesystem.FileSystemTeamFolder;
import io.github.qa.foundry.infrastructure.openapi.SwaggerContractReader;
import io.github.qa.foundry.infrastructure.persistence.proposal.InMemoryProposalStore;
import io.github.qa.foundry.infrastructure.persistence.proposal.RepositoryUnitOfWork;
import io.github.qa.foundry.infrastructure.teamspace.TeamFolderPullRequestLanguages;
import io.github.qa.foundry.infrastructure.yaml.YamlApiExamplesWriter;
import jakarta.enterprise.inject.Produces;
import jakarta.inject.Singleton;
import java.nio.file.Path;
import org.eclipse.microprofile.config.inject.ConfigProperty;

/**
 * Composition root of the Quarkus application: wires the use cases to the
 * adapters of foundry-infrastructure.
 */
@Singleton
public class FoundryApp {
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
   DrawSource drawSource() {
      return new DigestDrawSource();
   }

   @Produces
   @Singleton
   TeamFolder teamFolder(@ConfigProperty(name = "foundry.team-spaces.directory") Path directory) {
      return new FileSystemTeamFolder(directory);
   }

   @Produces
   @Singleton
   RetrieveGenerationSettingsHandler retrieveGenerationSettings(TeamFolder teamFolder) {
      return new RetrieveGenerationSettingsHandler(teamFolder);
   }

   @Produces
   @Singleton
   ListDictionariesHandler listDictionaries(TeamFolder teamFolder) {
      return new ListDictionariesHandler(teamFolder);
   }

   @Produces
   @Singleton
   RetrieveTeamSettingsHandler retrieveTeamSettings(TeamFolder teamFolder) {
      return new RetrieveTeamSettingsHandler(teamFolder);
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
   GenerateExamplesHandler generateExamples(RetrieveGenerationSettingsHandler retrieveSettings,
         ContractReader contractReader, ApiExamplesWriter apiExamplesWriter, SubmitProposalHandler submitProposal,
         DrawSource draws) {
      return new GenerateExamplesHandler(retrieveSettings, contractReader, apiExamplesWriter, submitProposal, draws);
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
   PullRequestLanguages pullRequestLanguages(TeamFolder teamFolder) {
      return new TeamFolderPullRequestLanguages(teamFolder);
   }

   @Produces
   @Singleton
   PreparePullRequestDescriptionHandler preparePullRequestDescription(ProposalRepository proposals,
         PullRequestLanguages languages) {
      return new PreparePullRequestDescriptionHandler(proposals, languages);
   }
}
