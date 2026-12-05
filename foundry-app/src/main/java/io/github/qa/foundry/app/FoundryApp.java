package io.github.qa.foundry.app;

import io.github.qa.foundry.infrastructure.microcks.ImporterRepositories;
import io.github.qa.foundry.application.proposal.command.AcceptAutomaticallyHandler;
import io.github.qa.foundry.application.proposal.command.CancelAutomaticAcceptanceHandler;
import io.github.qa.foundry.application.proposal.command.ProposalLocks;
import io.github.qa.foundry.application.proposal.port.AcceptanceSetting;
import io.github.qa.foundry.application.proposal.port.TeamAcceptanceRules;
import io.github.qa.foundry.application.teamcontext.api.AutomaticAcceptanceSetting;
import io.github.qa.foundry.application.teamcontext.api.RetrieveAutomaticAcceptance;
import io.github.qa.foundry.application.teamcontext.api.RetrieveAutomaticAcceptanceHandler;
import io.github.qa.foundry.application.design.command.ProposeImportedApiExamplesHandler;
import io.github.qa.foundry.application.teamcontext.port.InstanceBindings;
import io.github.qa.foundry.application.teamcontext.api.IdentifyRepositoryOwnerHandler;
import io.github.qa.foundry.application.design.api.ApiOwnership;
import io.github.qa.foundry.application.design.api.ApiChangeRights;
import io.github.qa.foundry.application.design.command.ProposeContractExamplesHandler;
import io.github.qa.foundry.application.design.command.ProposeScenarioExamplesHandler;
import io.github.qa.foundry.application.design.command.ProposeRepositoryContractExamplesHandler;
import io.github.qa.foundry.app.proposal.MessagesTeamFolderWording;
import io.github.qa.foundry.application.proposal.command.OpenTeamFolderPullRequestHandler;
import io.github.qa.foundry.application.proposal.query.PreviewTeamFolderChangeHandler;
import io.github.qa.foundry.application.teamcontext.api.ReviseTeamFolder;
import io.github.qa.foundry.application.teamcontext.api.ConfidenceThresholdSetting;
import io.github.qa.foundry.application.teamcontext.api.RetrieveConfidenceThreshold;
import io.github.qa.foundry.application.teamcontext.api.RetrieveConfidenceThresholdHandler;
import io.github.qa.foundry.application.teamcontext.port.TeamFolderFiles;
import io.github.qa.foundry.application.teamcontext.query.RetrieveTeamFolderHandler;
import io.github.qa.foundry.application.teamcontext.query.RetrieveSpaceSettingsHandler;
import io.github.qa.foundry.application.design.command.GenerateExamplesFromScenariosHandler;
import io.github.qa.foundry.application.design.command.GenerateExamplesHandler;
import io.github.qa.foundry.application.design.port.AiEngine;
import io.github.qa.foundry.application.design.port.AiOutputs;
import io.github.qa.foundry.application.design.query.ListAiEnginesHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveAiChoiceHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTeamSkillsHandler;
import io.github.qa.foundry.application.teamcontext.port.TeamSkillFiles;
import io.github.qa.foundry.application.teamcontext.query.ListTeamSkillsHandler;
import io.github.qa.foundry.infrastructure.skills.FileSystemTeamSkills;
import io.github.qa.foundry.application.design.port.AiUsageJournal;
import io.github.qa.foundry.application.design.port.ScenarioReader;
import io.github.qa.foundry.application.design.query.ScenarioLinks;
import io.github.qa.foundry.application.design.query.TraceScenariosHandler;
import io.github.qa.foundry.application.design.query.CheckScenarioFileHandler;
import io.github.qa.foundry.application.design.query.RetrieveChangeableImportedContractHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGherkinMappingsHandler;
import io.github.qa.foundry.application.teamcontext.port.TeamMappings;
import io.github.qa.foundry.application.teamcontext.port.TeamContractSources;
import io.github.qa.foundry.application.teamcontext.port.TeamTrafficMappings;
import io.github.qa.foundry.application.teamcontext.api.RetrievePrimarySourceHandler;
import io.github.qa.foundry.application.design.port.RepositoryContractFiles;
import io.github.qa.foundry.application.design.query.FindRepositoryContractsHandler;
import io.github.qa.foundry.application.teamcontext.api.RepositoryDeclaration;
import io.github.qa.foundry.application.teamcontext.command.SetUpTeamSpaceHandler;
import io.github.qa.foundry.application.teamcontext.port.SetupJournal;
import io.github.qa.foundry.application.teamcontext.port.TeamBindings;
import io.github.qa.foundry.application.teamcontext.port.TeamSetups;
import io.github.qa.foundry.application.teamcontext.query.RetrieveTeamSetupHandler;
import io.github.qa.foundry.infrastructure.filesystem.FileSystemTeamSetups;
import io.github.qa.foundry.infrastructure.persistence.teamcontext.FileSetupJournal;
import io.github.qa.foundry.infrastructure.persistence.teamcontext.FileMemoryJournal;
import io.github.qa.foundry.application.teamcontext.port.MemoryJournal;
import io.github.qa.foundry.application.teamcontext.api.RememberCorrectionHandler;
import io.github.qa.foundry.application.teamcontext.query.RetrieveTeamMemoryHandler;
import io.github.qa.foundry.application.teamcontext.command.DiscardLearnedValueHandler;
import io.github.qa.foundry.infrastructure.teamspace.ConfiguredTeamBindings;
import io.github.qa.foundry.infrastructure.filesystem.FileSystemTeamMappings;
import io.github.qa.foundry.infrastructure.gherkin.CucumberScenarioReader;
import io.github.qa.foundry.application.design.port.AlgorithmDeclarations;
import io.github.qa.foundry.application.design.port.ApiExamplesWriter;
import io.github.qa.foundry.application.design.port.ContractReader;
import io.github.qa.foundry.application.design.port.MicrocksContracts;
import io.github.qa.foundry.application.design.query.InspectContractHandler;
import io.github.qa.foundry.application.design.query.ListImportedApisHandler;
import io.github.qa.foundry.application.design.query.RetrieveImportedContractHandler;
import io.github.qa.foundry.infrastructure.microcks.MicrocksRestContracts;
import io.github.qa.foundry.app.design.OncePerRequestMicrocksContracts;
import io.github.qa.foundry.infrastructure.microcks.MicrocksServiceAccount;
import io.github.qa.foundry.infrastructure.microcks.NoMicrocks;
import io.github.qa.foundry.application.design.port.RepositoryContracts;
import io.github.qa.foundry.application.design.query.RetrieveRepositoryContractHandler;
import io.github.qa.foundry.application.proposal.command.MergeAutomaticallyHandler;
import io.github.qa.foundry.application.proposal.command.OpenPullRequestHandler;
import io.github.qa.foundry.application.proposal.command.PullRequestTrace;
import io.github.qa.foundry.application.teamcontext.api.RepositoryAccess;
import io.github.qa.foundry.application.proposal.port.PullRequestForge;
import io.github.qa.foundry.infrastructure.github.GitHubAccess;
import io.github.qa.foundry.infrastructure.github.GitHubAppKey;
import io.github.qa.foundry.infrastructure.azuredevops.AzureDevOpsAccess;
import io.github.qa.foundry.infrastructure.azuredevops.AzureDevOpsToken;
import io.github.qa.foundry.infrastructure.forge.ForgeRoutes;
import io.github.qa.foundry.domain.shared.Forge;
import java.util.Map;
import java.net.URI;
import java.time.Duration;
import java.time.Clock;
import java.util.List;
import java.util.Optional;
import io.github.qa.foundry.application.design.query.LoadAlgorithmCatalog;
import io.github.qa.foundry.application.design.query.LoadAlgorithmCatalogHandler;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.proposal.command.AcceptItemHandler;
import io.github.qa.foundry.application.proposal.api.CheckDeliveryHandler;
import io.github.qa.foundry.application.proposal.command.ApproveProposalHandler;
import io.github.qa.foundry.application.proposal.command.CorrectItemHandler;
import io.github.qa.foundry.infrastructure.yaml.YamlExampleCorrector;
import io.github.qa.foundry.infrastructure.checks.ContractValueConformance;
import io.github.qa.foundry.application.proposal.query.ValidateEditedValueHandler;
import io.github.qa.foundry.domain.proposal.ExampleEditing;
import io.github.qa.foundry.domain.proposal.ValueConformance;
import io.github.qa.foundry.application.proposal.command.EditPullRequestDescriptionHandler;
import io.github.qa.foundry.application.proposal.command.RejectItemHandler;
import io.github.qa.foundry.application.proposal.port.ContractChangeJournal;
import io.github.qa.foundry.application.proposal.port.DecisionClock;
import io.github.qa.foundry.application.proposal.port.DecisionJournal;
import io.github.qa.foundry.domain.proposal.DeliveryChecks;
import io.github.qa.foundry.application.proposal.query.ListDecisionsHandler;
import io.github.qa.foundry.application.proposal.query.PreviewDeliveryHandler;
import io.github.qa.foundry.infrastructure.checks.ParsedDeliveryChecks;
import io.github.qa.foundry.infrastructure.clock.SystemDecisionClock;
import io.github.qa.foundry.application.proposal.query.ListContractChangesHandler;
import io.github.qa.foundry.infrastructure.persistence.proposal.FileContractChangeJournal;
import io.github.qa.foundry.infrastructure.persistence.proposal.FileDecisionJournal;
import io.github.qa.foundry.application.proposal.port.ArchiveWriter;
import io.github.qa.foundry.application.proposal.port.PullRequestLanguages;
import io.github.qa.foundry.application.proposal.port.UnitOfWork;
import io.github.qa.foundry.application.proposal.query.DownloadExamplesArchiveHandler;
import io.github.qa.foundry.application.proposal.query.PreparePullRequestDescriptionHandler;
import io.github.qa.foundry.application.proposal.query.ReportOperationCoverageHandler;
import io.github.qa.foundry.application.proposal.query.ReportScenarioTracesHandler;
import io.github.qa.foundry.application.proposal.query.RetrieveProposalHandler;
import io.github.qa.foundry.application.proposal.port.ConfidenceThresholds;
import io.github.qa.foundry.application.proposal.port.ReviewThreshold;
import io.github.qa.foundry.application.proposal.query.RetrieveSourceContractHandler;
import io.github.qa.foundry.application.proposal.query.SummarizeOpenProposalsHandler;
import io.github.qa.foundry.app.shared.Messages;
import io.github.qa.foundry.app.proposal.MessagesPullRequestWording;
import io.github.qa.foundry.application.proposal.query.DeliveryGate;
import io.github.qa.foundry.application.proposal.query.PullRequestDescriptions;
import io.github.qa.foundry.application.proposal.query.ReviewPage;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGenerationSettingsHandler;
import io.github.qa.foundry.application.teamcontext.port.TeamFolder;
import io.github.qa.foundry.application.teamcontext.query.ListDictionariesHandler;
import io.github.qa.foundry.application.teamcontext.query.RetrieveTeamSettingsHandler;
import io.github.qa.foundry.domain.design.AlgorithmCatalog;
import io.github.qa.foundry.domain.design.DuplicateAlgorithm;
import io.github.qa.foundry.domain.proposal.ProposalRepository;
import io.github.qa.foundry.domain.proposal.RejectionFilter;
import io.github.qa.foundry.domain.design.DrawSource;
import io.github.qa.foundry.domain.shared.Language;
import io.github.qa.foundry.infrastructure.archive.ZipArchiveWriter;
import io.github.qa.foundry.infrastructure.draws.DigestDrawSource;
import io.github.qa.foundry.infrastructure.filesystem.FileSystemTeamFolder;
import io.github.qa.foundry.infrastructure.openapi.SwaggerContractReader;
import io.github.qa.foundry.infrastructure.persistence.proposal.FileProposalStore;
import io.github.qa.foundry.infrastructure.persistence.proposal.RepositoryUnitOfWork;
import io.github.qa.foundry.infrastructure.plugin.ServiceLoaderAlgorithmDeclarations;
import io.github.qa.foundry.infrastructure.teamspace.TeamFolderPullRequestLanguages;
import io.github.qa.foundry.infrastructure.yaml.YamlApiExamplesWriter;
import io.github.qa.foundry.infrastructure.yaml.YamlRejectionFilter;
import io.quarkus.runtime.Startup;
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

   /** The first launch of each team space, in its own team folder (E5.6). */
   @Produces
   @Singleton
   TeamSetups teamSetups(@ConfigProperty(name = "foundry.team-spaces.directory") Path directory) {
      return new FileSystemTeamSetups(directory);
   }

   @Produces
   @Singleton
   RetrieveTeamSetupHandler retrieveTeamSetup(TeamSetups setups) {
      return new RetrieveTeamSetupHandler(setups);
   }

   /**
    * The repositories an administrator bound to each team space, set by
    * {@code foundry.github.team-bindings} (GitHub owners or repositories) and
    * {@code foundry.azure-devops.team-bindings} (Azure DevOps organizations,
    * projects or repositories) (E5.6, §11 Isolation): a team space without binding
    * reaches no repository; they also tell the team that owns each repository,
    * hence each API (API ownership rule).
    */
   @Produces
   @Singleton
   ConfiguredTeamBindings teamBindings(
         @ConfigProperty(name = "foundry.github.team-bindings") Optional<List<String>> gitHub,
         @ConfigProperty(name = "foundry.azure-devops.team-bindings") Optional<List<String>> azureDevOps) {
      return new ConfiguredTeamBindings(gitHub.orElseGet(List::of), azureDevOps.orElseGet(List::of));
   }

   /**
    * The API ownership rule: an API belongs to the team bound to the repository of
    * its Microcks importer; without one, it is common.
    */
   @Produces
   @Singleton
   ApiOwnership apiOwnership(MicrocksContracts microcks, IdentifyRepositoryOwnerHandler owners) {
      return new ApiOwnership(microcks, owners);
   }

   /** The team an administrator bound each repository to (API ownership rule). */
   @Produces
   @Singleton
   IdentifyRepositoryOwnerHandler identifyRepositoryOwner(InstanceBindings bindings) {
      return new IdentifyRepositoryOwnerHandler(bindings);
   }

   /**
    * Whether a team may propose examples of a contract it brings, when Microcks
    * holds its API (API ownership rule).
    */
   @Produces
   @Singleton
   ApiChangeRights apiChangeRights(ApiOwnership ownership, ContractReader contractReader) {
      return new ApiChangeRights(ownership, contractReader);
   }

   @Produces
   @Singleton
   ProposeContractExamplesHandler proposeContractExamples(ApiChangeRights rights,
         GenerateExamplesHandler generateExamples) {
      return new ProposeContractExamplesHandler(rights, generateExamples);
   }

   @Produces
   @Singleton
   ProposeScenarioExamplesHandler proposeScenarioExamples(ApiChangeRights rights,
         GenerateExamplesFromScenariosHandler generateExamples) {
      return new ProposeScenarioExamplesHandler(rights, generateExamples);
   }

   @Produces
   @Singleton
   ProposeRepositoryContractExamplesHandler proposeRepositoryContractExamples(IdentifyRepositoryOwnerHandler owners,
         RetrieveRepositoryContractHandler contracts, ProposeContractExamplesHandler proposeExamples) {
      return new ProposeRepositoryContractExamplesHandler(owners, contracts, proposeExamples);
   }

   /** Who set up each team space, and when, beside the decisions (§11 Audit). */
   @Produces
   @Singleton
   SetupJournal setupJournal(@ConfigProperty(name = "foundry.decisions.directory") Path directory) {
      return new FileSetupJournal(directory, Clock.systemUTC());
   }

   @Produces
   @Singleton
   SetUpTeamSpaceHandler setUpTeamSpace(TeamSetups setups, TeamBindings bindings, SetupJournal journal) {
      return new SetUpTeamSpaceHandler(setups, bindings, journal);
   }

   /**
    * The contract files of a repository an administrator bound to the team space
    * (E5.6, §11 Isolation); listed on GitHub or Azure DevOps.
    */
   @Produces
   @Singleton
   FindRepositoryContractsHandler findRepositoryContracts(GitHubAccess gitHub, AzureDevOpsAccess azureDevOps,
         TeamBindings bindings) {
      RepositoryContractFiles files = new ForgeRoutes(Map.of(), Map.of(),
            Map.of(Forge.GITHUB, gitHub.files(), Forge.AZURE_DEVOPS, azureDevOps.files()));
      return new FindRepositoryContractsHandler(files, new RepositoryDeclaration(bindings));
   }

   @Produces
   @Singleton
   ArchiveWriter archiveWriter() {
      return new ZipArchiveWriter();
   }

   /**
    * The proposals of every team space, one file each beside the decision journal
    * in the directory set by {@code foundry.decisions.directory}, which replicas
    * share (EP-008-S06, PRD §11 Scalability); also the {@code KeptProposals} the
    * retention purges.
    */
   @Produces
   @Singleton
   FileProposalStore proposalRepository(@ConfigProperty(name = "foundry.decisions.directory") Path directory) {
      return new FileProposalStore(directory, Clock.systemUTC());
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

   /**
    * The APIs imported in Microcks, read with a read-only service account (E1.1),
    * once per HTTP request.
    */
   @Produces
   @Singleton
   @Startup
   MicrocksContracts microcksContracts(@ConfigProperty(name = "foundry.microcks.url") Optional<String> url,
         @ConfigProperty(name = "foundry.microcks.timeout", defaultValue = "2s") Duration timeout,
         @ConfigProperty(name = "foundry.microcks.client-id", defaultValue = "foundry-reader") String clientId,
         @ConfigProperty(name = "foundry.microcks.client-secret-path") Optional<Path> clientSecret,
         @ConfigProperty(name = "foundry.microcks.token-url") Optional<URI> tokenUrl,
         @ConfigProperty(name = "foundry.github.url", defaultValue = "https://api.github.com") URI gitHub,
         @ConfigProperty(name = "foundry.azure-devops.url", defaultValue = "https://dev.azure.com") URI azureDevOps) {
      MicrocksServiceAccount reader = MicrocksServiceAccount.withSecretFile(tokenUrl, clientId, clientSecret);
      return url.<MicrocksContracts>map(
            microcks -> new OncePerRequestMicrocksContracts(new MicrocksRestContracts(URI.create(microcks), timeout,
                  reader, new ImporterRepositories(gitHub, azureDevOps))))
            .orElseGet(NoMicrocks::new);
   }

   /**
    * GitHub as the GitHub App {@code foundry.github-app.id}, whose private key is
    * the file {@code foundry.github-app.private-key-path} mounted from an existing
    * Secret, at the explicit API URL {@code foundry.github.url} (E1.1, E1.5).
    * Without an App ID, no repository is read nor written. A bad configuration
    * stops the start.
    */
   @Produces
   @Singleton
   @Startup
   GitHubAccess gitHubAccess(
         @ConfigProperty(name = "foundry.github.url", defaultValue = "https://api.github.com") URI url,
         @ConfigProperty(name = "foundry.github.timeout", defaultValue = "5s") Duration timeout,
         @ConfigProperty(name = "foundry.github-app.id") Optional<String> appId,
         @ConfigProperty(name = "foundry.github-app.private-key-path") Optional<Path> privateKey) {
      return appId
            .map(id -> GitHubAccess.of(url, timeout,
                  GitHubAppKey.fromFile(id,
                        privateKey.orElseThrow(() -> new IllegalStateException(
                              "foundry.github-app.private-key-path is required with foundry.github-app.id")))))
            .orElseGet(GitHubAccess::none);
   }

   /**
    * Azure DevOps with the token of the file
    * {@code foundry.azure-devops.token-path} mounted from an existing Secret, a
    * personal access token or a service principal's bearer token
    * ({@code foundry.azure-devops.token-kind}), at the explicit URL
    * {@code foundry.azure-devops.url} (E1.1, E1.5). Without a token file, no Azure
    * DevOps repository is read nor written. A bad configuration stops the start.
    */
   @Produces
   @Singleton
   @Startup
   AzureDevOpsAccess azureDevOpsAccess(
         @ConfigProperty(name = "foundry.azure-devops.url", defaultValue = "https://dev.azure.com") URI url,
         @ConfigProperty(name = "foundry.azure-devops.timeout", defaultValue = "5s") Duration timeout,
         @ConfigProperty(name = "foundry.azure-devops.token-path") Optional<Path> tokenPath,
         @ConfigProperty(name = "foundry.azure-devops.token-kind", defaultValue = "pat") String tokenKind) {
      return tokenPath.map(path -> AzureDevOpsAccess.of(url, timeout, AzureDevOpsToken.fromFile(path, tokenKind)))
            .orElseGet(AzureDevOpsAccess::none);
   }

   /** Each contract is read by the gateway of its repository's forge. */
   @Produces
   @Singleton
   RepositoryContracts repositoryContracts(GitHubAccess gitHub, AzureDevOpsAccess azureDevOps) {
      return forgeRoutes(gitHub, azureDevOps);
   }

   /** Each pull request is opened by the gateway of its repository's forge. */
   @Produces
   @Singleton
   PullRequestForge pullRequestForge(GitHubAccess gitHub, AzureDevOpsAccess azureDevOps) {
      return forgeRoutes(gitHub, azureDevOps);
   }

   private static ForgeRoutes forgeRoutes(GitHubAccess gitHub, AzureDevOpsAccess azureDevOps) {
      return new ForgeRoutes(Map.of(Forge.GITHUB, gitHub.contracts(), Forge.AZURE_DEVOPS, azureDevOps.contracts()),
            Map.of(Forge.GITHUB, gitHub.pullRequests(), Forge.AZURE_DEVOPS, azureDevOps.pullRequests()));
   }

   /**
    * The repositories a team space reaches (E1.1, E1.5, E5.6, §11 Isolation):
    * those its {@code .foundry/config.yaml} names and an administrator bound to
    * it; none otherwise.
    */
   @Produces
   @Singleton
   RepositoryAccess repositoryAccess(@ConfigProperty(name = "foundry.team-spaces.directory") Path directory,
         TeamBindings bindings) {
      return new RepositoryAccess(new FileSystemTeamFolder(directory), bindings);
   }

   @Produces
   @Singleton
   RetrieveRepositoryContractHandler retrieveRepositoryContract(RepositoryContracts repositories,
         RepositoryAccess access) {
      return new RetrieveRepositoryContractHandler(repositories, access);
   }

   @Produces
   @Singleton
   OpenPullRequestHandler openPullRequest(ProposalRepository proposals, UnitOfWork unitOfWork, DeliveryGate gate,
         PullRequestForge forge, RepositoryAccess access, IdentifyRepositoryOwnerHandler owners,
         MergeAutomaticallyHandler mergeAutomatically, DecisionJournal journal, DecisionClock clock) {
      return new OpenPullRequestHandler(proposals, unitOfWork, gate, forge, access, owners,
            mergeAutomatically::schedule, new PullRequestTrace(journal, clock));
   }

   @Produces
   @Singleton
   ListImportedApisHandler listImportedApis(ApiOwnership ownership) {
      return new ListImportedApisHandler(ownership);
   }

   @Produces
   @Singleton
   ProposeImportedApiExamplesHandler proposeImportedApiExamples(ApiOwnership ownership,
         RetrieveImportedContractHandler contracts, GenerateExamplesHandler generateExamples) {
      return new ProposeImportedApiExamplesHandler(ownership, contracts, generateExamples);
   }

   @Produces
   @Singleton
   RetrieveImportedContractHandler retrieveImportedContract(MicrocksContracts microcks) {
      return new RetrieveImportedContractHandler(microcks);
   }

   @Produces
   @Singleton
   RetrieveChangeableImportedContractHandler retrieveChangeableImportedContract(ApiOwnership ownership,
         RetrieveImportedContractHandler contracts) {
      return new RetrieveChangeableImportedContractHandler(ownership, contracts);
   }

   /**
    * A submission followed by the team's explicit rule of automatic acceptance
    * (E4.3): deny by default, journaled, only when the checks of E1.10 find
    * nothing.
    */
   @Produces
   @Singleton
   SubmitProposalHandler submitProposal(UnitOfWork unitOfWork, AcceptAutomaticallyHandler acceptAutomatically) {
      return new SubmitProposalHandler(unitOfWork, acceptAutomatically::handle);
   }

   @Produces
   @Singleton
   AcceptAutomaticallyHandler acceptAutomatically(ProposalRepository proposals, UnitOfWork unitOfWork,
         DecisionJournal journal, DecisionClock clock, DeliveryGate gate, TeamAcceptanceRules rules) {
      return new AcceptAutomaticallyHandler(proposals, unitOfWork, journal, clock, gate, rules);
   }

   @Produces
   @Singleton
   CancelAutomaticAcceptanceHandler cancelAutomaticAcceptance(ProposalRepository proposals, UnitOfWork unitOfWork,
         DecisionJournal journal, DecisionClock clock, RejectionFilter rejectionFilter, ProposalLocks locks) {
      return new CancelAutomaticAcceptanceHandler(proposals, unitOfWork, journal, clock, rejectionFilter, locks);
   }

   /**
    * Whether each team space allows automatic acceptance, and its threshold, and
    * whether it also allows the automatic merge, as Team context reads them from
    * its {@code config.yaml} (E4.3): deny by default.
    */
   @Produces
   @Singleton
   TeamAcceptanceRules teamAcceptanceRules(TeamFolderFiles files) {
      RetrieveAutomaticAcceptanceHandler settings = new RetrieveAutomaticAcceptanceHandler(files);
      return teamSpace -> {
         AutomaticAcceptanceSetting setting = settings.handle(new RetrieveAutomaticAcceptance(teamSpace));
         return new AcceptanceSetting(setting.allowed(),
               new ReviewThreshold(setting.threshold().threshold().value(), setting.threshold().valid()),
               setting.mergeAllowed());
      };
   }

   @Produces
   @Singleton
   GenerateExamplesHandler generateExamples(RetrieveGenerationSettingsHandler retrieveSettings,
         ContractReader contractReader, ApiExamplesWriter apiExamplesWriter, SubmitProposalHandler submitProposal,
         AlgorithmCatalog catalog, DrawSource draws, RetrieveAiChoiceHandler retrieveAiChoice, AiEngine engine,
         AiUsageJournal aiUsageJournal, RetrieveTeamSkillsHandler retrieveSkills, AiOutputs aiOutputs) {
      return new GenerateExamplesHandler(retrieveSettings, contractReader, apiExamplesWriter, submitProposal, catalog,
            draws, retrieveAiChoice, engine, aiUsageJournal, retrieveSkills, aiOutputs);
   }

   /**
    * The skills and agents of the company ({@code <directory>/.foundry/skills/})
    * and of each team space, read again at each call (E4.1).
    */
   @Produces
   @Singleton
   TeamSkillFiles teamSkillFiles(@ConfigProperty(name = "foundry.team-spaces.directory") Path directory) {
      return new FileSystemTeamSkills(directory);
   }

   @Produces
   @Singleton
   RetrieveTeamSkillsHandler retrieveTeamSkills(TeamSkillFiles files) {
      return new RetrieveTeamSkillsHandler(files);
   }

   @Produces
   @Singleton
   ListTeamSkillsHandler listTeamSkills(TeamSkillFiles files) {
      return new ListTeamSkillsHandler(files);
   }

   @Produces
   @Singleton
   RetrieveAiChoiceHandler retrieveAiChoice(@ConfigProperty(name = "foundry.team-spaces.directory") Path directory) {
      return new RetrieveAiChoiceHandler(new FileSystemTeamFolder(directory));
   }

   @Produces
   @Singleton
   ListAiEnginesHandler listAiEngines(AiEngine engine, RetrieveAiChoiceHandler retrieveAiChoice) {
      return new ListAiEnginesHandler(engine, retrieveAiChoice);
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
   ScenarioReader scenarioReader() {
      return new CucumberScenarioReader();
   }

   @Produces
   @Singleton
   TeamMappings teamMappings(@ConfigProperty(name = "foundry.team-spaces.directory") Path directory) {
      return new FileSystemTeamMappings(directory);
   }

   /** The section {@code traffic} of each team's {@code mappings.yaml} (E2.4). */
   @Produces
   @Singleton
   TeamTrafficMappings teamTrafficMappings(@ConfigProperty(name = "foundry.team-spaces.directory") Path directory) {
      return new FileSystemTeamMappings(directory);
   }

   /**
    * The primary source each team designates in its {@code config.yaml} (E2.4).
    */
   @Produces
   @Singleton
   TeamContractSources teamContractSources(@ConfigProperty(name = "foundry.team-spaces.directory") Path directory) {
      return new FileSystemTeamFolder(directory);
   }

   @Produces
   @Singleton
   RetrievePrimarySourceHandler retrievePrimarySource(TeamContractSources sources) {
      return new RetrievePrimarySourceHandler(sources);
   }

   @Produces
   @Singleton
   ScenarioLinks scenarioLinks(TeamMappings teamMappings, ScenarioReader scenarioReader) {
      return new ScenarioLinks(new RetrieveGherkinMappingsHandler(teamMappings), scenarioReader);
   }

   @Produces
   @Singleton
   GenerateExamplesFromScenariosHandler generateExamplesFromScenarios(
         RetrieveGenerationSettingsHandler retrieveSettings, ContractReader contractReader, ScenarioLinks scenarioLinks,
         ApiExamplesWriter apiExamplesWriter, SubmitProposalHandler submitProposal, DrawSource draws) {
      return new GenerateExamplesFromScenariosHandler(retrieveSettings, contractReader, scenarioLinks,
            apiExamplesWriter, submitProposal, draws);
   }

   @Produces
   @Singleton
   TraceScenariosHandler traceScenarios(ContractReader contractReader, ScenarioLinks scenarioLinks) {
      return new TraceScenariosHandler(contractReader, scenarioLinks);
   }

   @Produces
   @Singleton
   CheckScenarioFileHandler checkScenarioFile(ContractReader contractReader, ScenarioLinks scenarioLinks) {
      return new CheckScenarioFileHandler(contractReader, scenarioLinks);
   }

   @Produces
   @Singleton
   RetrieveProposalHandler retrieveProposal(ProposalRepository proposals, TeamAcceptanceRules rules) {
      return RetrieveProposalHandler.withAcceptance(proposals, rules);
   }

   /**
    * The confidence threshold of each team space, as Team context reads it from
    * its {@code config.yaml} (E4.3, E5.3).
    */
   private static ConfidenceThresholds confidenceThresholds(TeamFolderFiles files) {
      RetrieveConfidenceThresholdHandler thresholds = new RetrieveConfidenceThresholdHandler(files);
      return teamSpace -> {
         ConfidenceThresholdSetting setting = thresholds.handle(new RetrieveConfidenceThreshold(teamSpace));
         return new ReviewThreshold(setting.threshold().value(), setting.valid());
      };
   }

   @Produces
   @Singleton
   SummarizeOpenProposalsHandler summarizeOpenProposals(ProposalRepository proposals, TeamFolderFiles files) {
      return new SummarizeOpenProposalsHandler(proposals, confidenceThresholds(files));
   }

   @Produces
   @Singleton
   RetrieveSourceContractHandler retrieveSourceContract(ProposalRepository proposals) {
      return new RetrieveSourceContractHandler(proposals);
   }

   @Produces
   @Singleton
   ReportOperationCoverageHandler reportOperationCoverage(ProposalRepository proposals) {
      return new ReportOperationCoverageHandler(proposals);
   }

   @Produces
   @Singleton
   ReportScenarioTracesHandler reportScenarioTraces(ProposalRepository proposals) {
      return new ReportScenarioTracesHandler(proposals);
   }

   @Produces
   @Singleton
   AcceptItemHandler acceptItem(ProposalRepository proposals, UnitOfWork unitOfWork, DecisionJournal journal,
         DecisionClock clock) {
      return new AcceptItemHandler(proposals, unitOfWork, journal, clock);
   }

   @Produces
   @Singleton
   RejectItemHandler rejectItem(ProposalRepository proposals, UnitOfWork unitOfWork, DecisionJournal journal,
         DecisionClock clock) {
      return new RejectItemHandler(proposals, unitOfWork, journal, clock);
   }

   /**
    * A correction of an item, held against the schema of the contract (E5.5), then
    * written into its example by the YAML corrector of APIExamples files (E5.1).
    */
   @Produces
   @Singleton
   CorrectItemHandler correctItem(ProposalRepository proposals, UnitOfWork unitOfWork, DecisionJournal journal,
         DecisionClock clock, ValueConformance valueConformance, MemoryJournal memory) {
      return new CorrectItemHandler(proposals, unitOfWork, journal, clock,
            new ExampleEditing(valueConformance, new YamlExampleCorrector()), new RememberCorrectionHandler(memory));
   }

   /**
    * The team memory (E4.2, PRD H1): the values each team space learned while
    * reviewing, one {@code <team space>/memory.jsonl} each under the directory set
    * by {@code foundry.decisions.directory}, beside the decision journal.
    */
   @Produces
   @Singleton
   MemoryJournal memoryJournal(@ConfigProperty(name = "foundry.decisions.directory") Path directory) {
      return new FileMemoryJournal(directory, Clock.systemUTC());
   }

   @Produces
   @Singleton
   RetrieveTeamMemoryHandler retrieveTeamMemory(MemoryJournal memory, TeamFolder teamFolder) {
      return new RetrieveTeamMemoryHandler(memory, teamFolder);
   }

   @Produces
   @Singleton
   DiscardLearnedValueHandler discardLearnedValue(MemoryJournal memory, TeamFolder teamFolder) {
      return new DiscardLearnedValueHandler(memory, teamFolder);
   }

   /**
    * The schema of the contract an edited value is held against, read by
    * swagger-parser and checked by networknt json-schema-validator (E5.5).
    */
   @Produces
   @Singleton
   ValueConformance valueConformance() {
      return new ContractValueConformance();
   }

   /** What the contract says of a value a person is typing (E5.5). */
   @Produces
   @Singleton
   ValidateEditedValueHandler validateEditedValue(ProposalRepository proposals, ValueConformance valueConformance) {
      return new ValidateEditedValueHandler(proposals, valueConformance);
   }

   /**
    * The decision journal of every team space, one file each under the directory
    * set by {@code foundry.decisions.directory} (E1.13, PRD §11 Audit).
    */
   @Produces
   @Singleton
   DecisionJournal decisionJournal(@ConfigProperty(name = "foundry.decisions.directory") Path directory) {
      return new FileDecisionJournal(directory);
   }

   /**
    * The contract changes journal of every team space, beside its decisions
    * (E1.13, PRD §11 Audit).
    */
   @Produces
   @Singleton
   ContractChangeJournal contractChangeJournal(@ConfigProperty(name = "foundry.decisions.directory") Path directory) {
      return new FileContractChangeJournal(directory);
   }

   @Produces
   @Singleton
   ListContractChangesHandler listContractChanges(ContractChangeJournal journal) {
      return new ListContractChangesHandler(journal);
   }

   @Produces
   @Singleton
   DecisionClock decisionClock() {
      return new SystemDecisionClock();
   }

   @Produces
   @Singleton
   ListDecisionsHandler listDecisions(DecisionJournal journal, ProposalRepository proposals) {
      return new ListDecisionsHandler(journal, proposals);
   }

   @Produces
   @Singleton
   ApproveProposalHandler approveProposal(ProposalRepository proposals, UnitOfWork unitOfWork, DeliveryGate gate) {
      return new ApproveProposalHandler(proposals, unitOfWork, gate);
   }

   /**
    * The address of the review page a pull request links each breaking change to
    * (E1.20), set for the deployment by {@code foundry.review-page.url}.
    */
   @Produces
   @Singleton
   ReviewPage reviewPage(@ConfigProperty(name = "foundry.review-page.url") URI address) {
      return new ReviewPage(address);
   }

   @Produces
   @Singleton
   PullRequestDescriptions pullRequestDescriptions(PullRequestLanguages languages, ReviewPage reviewPage) {
      return new PullRequestDescriptions(languages, new MessagesPullRequestWording(), reviewPage);
   }

   /** Every way out of Foundry passes this gate (E1.10, P-I5). */
   @Produces
   @Singleton
   DeliveryGate deliveryGate(RejectionFilter rejectionFilter, PullRequestDescriptions descriptions,
         DeliveryChecks deliveryChecks) {
      return new DeliveryGate(rejectionFilter, descriptions, deliveryChecks);
   }

   @Produces
   @Singleton
   RejectionFilter rejectionFilter() {
      return new YamlRejectionFilter();
   }

   @Produces
   @Singleton
   DeliveryChecks deliveryChecks() {
      return new ParsedDeliveryChecks();
   }

   @Produces
   @Singleton
   PreviewDeliveryHandler previewDelivery(ProposalRepository proposals, DeliveryGate gate) {
      return new PreviewDeliveryHandler(proposals, gate);
   }

   @Produces
   @Singleton
   CheckDeliveryHandler checkDelivery(ProposalRepository proposals, DeliveryGate gate) {
      return new CheckDeliveryHandler(proposals, gate);
   }

   @Produces
   @Singleton
   EditPullRequestDescriptionHandler editPullRequestDescription(ProposalRepository proposals, UnitOfWork unitOfWork) {
      return new EditPullRequestDescriptionHandler(proposals, unitOfWork);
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
         PullRequestDescriptions descriptions) {
      return new PreparePullRequestDescriptionHandler(proposals, descriptions);
   }

   /**
    * The texts of each team space's folder for their edition (E5.3); nothing is
    * written there.
    */
   @Produces
   @Singleton
   TeamFolderFiles teamFolderFiles(@ConfigProperty(name = "foundry.team-spaces.directory") Path directory) {
      return new FileSystemTeamFolder(directory);
   }

   @Produces
   @Singleton
   ReviseTeamFolder reviseTeamFolder(TeamFolderFiles files, TeamFolder teamFolder, MemoryJournal memory) {
      return new ReviseTeamFolder(files, teamFolder, memory);
   }

   /**
    * The pull request language and the retention of a team space, read from its
    * own config.yaml for the Settings screen (PRD §19, §10).
    */
   @Produces
   @Singleton
   RetrieveSpaceSettingsHandler retrieveSpaceSettings(TeamFolderFiles files) {
      return new RetrieveSpaceSettingsHandler(files);
   }

   @Produces
   @Singleton
   RetrieveTeamFolderHandler retrieveTeamFolder(TeamFolder teamFolder, TeamFolderFiles files,
         @ConfigProperty(name = "foundry.team-spaces.directory") Path directory, RepositoryAccess access) {
      return new RetrieveTeamFolderHandler(teamFolder, files, new FileSystemTeamFolder(directory), access);
   }

   @Produces
   @Singleton
   PreviewTeamFolderChangeHandler previewTeamFolderChange(ReviseTeamFolder revise, PullRequestLanguages languages) {
      return new PreviewTeamFolderChangeHandler(revise, languages, new MessagesTeamFolderWording());
   }

   @Produces
   @Singleton
   OpenTeamFolderPullRequestHandler openTeamFolderPullRequest(RepositoryAccess access,
         IdentifyRepositoryOwnerHandler owners, ReviseTeamFolder revise, PullRequestLanguages languages,
         PullRequestForge forge) {
      return new OpenTeamFolderPullRequestHandler(access, owners, revise, languages, new MessagesTeamFolderWording(),
            forge);
   }
}
