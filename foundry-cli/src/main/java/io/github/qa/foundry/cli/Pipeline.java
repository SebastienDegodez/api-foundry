package io.github.qa.foundry.cli;

import io.github.qa.foundry.application.design.command.GenerateExamples;
import io.github.qa.foundry.application.design.command.GenerateExamplesHandler;
import io.github.qa.foundry.application.design.port.ApiExamplesWriter;
import io.github.qa.foundry.application.design.query.ContractOverview;
import io.github.qa.foundry.application.design.query.InspectContract;
import io.github.qa.foundry.application.design.query.InspectContractHandler;
import io.github.qa.foundry.application.design.query.LoadAlgorithmCatalog;
import io.github.qa.foundry.application.design.query.LoadAlgorithmCatalogHandler;
import io.github.qa.foundry.application.proposal.api.CheckDelivery;
import io.github.qa.foundry.application.proposal.api.CheckDeliveryHandler;
import io.github.qa.foundry.application.proposal.api.DeliveryVerdict;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.proposal.query.DeliveryGate;
import io.github.qa.foundry.application.proposal.query.ExportDelivery;
import io.github.qa.foundry.application.proposal.query.ExportDeliveryHandler;
import io.github.qa.foundry.application.proposal.query.OperationCoverageReport;
import io.github.qa.foundry.application.proposal.query.PullRequestDescriptions;
import io.github.qa.foundry.application.proposal.query.ReportOperationCoverage;
import io.github.qa.foundry.application.proposal.query.ReportOperationCoverageHandler;
import io.github.qa.foundry.application.proposal.query.ReviewPage;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGenerationSettingsHandler;
import io.github.qa.foundry.application.teamcontext.port.TeamFolder;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.Technique;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ProposalRepository;
import io.github.qa.foundry.infrastructure.archive.ZipArchiveWriter;
import io.github.qa.foundry.infrastructure.checks.ParsedDeliveryChecks;
import io.github.qa.foundry.infrastructure.draws.DigestDrawSource;
import io.github.qa.foundry.infrastructure.filesystem.FileSystemTeamFolder;
import io.github.qa.foundry.infrastructure.openapi.SwaggerContractReader;
import io.github.qa.foundry.infrastructure.persistence.proposal.InMemoryProposalStore;
import io.github.qa.foundry.infrastructure.persistence.proposal.RepositoryUnitOfWork;
import io.github.qa.foundry.infrastructure.plugin.ServiceLoaderAlgorithmDeclarations;
import io.github.qa.foundry.infrastructure.teamspace.TeamFolderPullRequestLanguages;
import io.github.qa.foundry.infrastructure.yaml.YamlRejectionFilter;
import java.util.List;
import java.util.Optional;
import java.util.UUID;

/**
 * The use cases of the web page wired for one pipeline run, in one team space,
 * then chained in the order the page calls them: inspect the contract,
 * generate, check, report the coverage per operation, export the checked files
 * when no check failed (E1.6, E1.10, E5.4). Proposals live in memory for the
 * run.
 */
final class Pipeline {
   private final TeamSpaceFolder folder;
   private final InspectContractHandler inspectContract;
   private final GenerateExamplesHandler generateExamples;
   private final CheckDeliveryHandler checkDelivery;
   private final ReportOperationCoverageHandler reportCoverage;
   private final ExportDeliveryHandler exportDelivery;

   Pipeline(TeamSpaceFolder folder, ApiExamplesWriter apiExamplesWriter, ReviewPage reviewPage) {
      this.folder = folder;
      SwaggerContractReader contractReader = new SwaggerContractReader();
      TeamFolder teamFolder = new FileSystemTeamFolder(folder.directory());
      ProposalRepository proposals = new InMemoryProposalStore();
      DeliveryGate gate = new DeliveryGate(new YamlRejectionFilter(),
            new PullRequestDescriptions(new TeamFolderPullRequestLanguages(teamFolder),
                  new MessagesPullRequestWording(), reviewPage),
            new ParsedDeliveryChecks());
      this.inspectContract = new InspectContractHandler(contractReader);
      this.generateExamples = new GenerateExamplesHandler(new RetrieveGenerationSettingsHandler(teamFolder),
            contractReader, apiExamplesWriter, new SubmitProposalHandler(new RepositoryUnitOfWork(proposals)),
            new LoadAlgorithmCatalogHandler(new ServiceLoaderAlgorithmDeclarations())
                  .handle(new LoadAlgorithmCatalog()),
            new DigestDrawSource());
      this.checkDelivery = new CheckDeliveryHandler(proposals, gate);
      this.reportCoverage = new ReportOperationCoverageHandler(proposals);
      this.exportDelivery = new ExportDeliveryHandler(proposals, gate, new ZipArchiveWriter());
   }

   PipelineResult run(ContractDocument contract, List<Technique> techniques) {
      ProposalId proposal = new ProposalId(UUID.randomUUID().toString());
      ContractOverview overview = inspectContract.handle(new InspectContract(contract));
      generateExamples.handle(new GenerateExamples(proposal.value(), folder.teamSpace(), contract, techniques));
      DeliveryVerdict verdict = checkDelivery.handle(new CheckDelivery(proposal.value(), folder.teamSpace()));
      OperationCoverageReport coverage = reportCoverage
            .handle(new ReportOperationCoverage(proposal, folder.teamSpace(), overview.operations()));
      return new PipelineResult(overview, coverage, verdict, Optional.of(verdict).filter(DeliveryVerdict::deliverable)
            .map(deliverable -> exportDelivery.handle(new ExportDelivery(proposal, folder.teamSpace()))));
   }
}
