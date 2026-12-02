package io.github.qa.foundry.app.proposal;

import io.github.qa.foundry.app.shared.ContractUpload;
import io.github.qa.foundry.app.shared.CallerTeamSpace;
import io.github.qa.foundry.application.design.command.GenerateExamples;
import io.github.qa.foundry.application.design.command.GenerateExamplesFromScenarios;
import io.github.qa.foundry.application.design.command.GenerateExamplesFromScenariosHandler;
import io.github.qa.foundry.application.design.command.GenerateExamplesHandler;
import io.github.qa.foundry.application.design.query.TraceScenarios;
import io.github.qa.foundry.application.design.query.TraceScenariosHandler;
import io.github.qa.foundry.app.shared.FeatureUpload;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.FeatureDocument;
import io.github.qa.foundry.domain.design.ScenarioCoverage;
import io.github.qa.foundry.application.proposal.command.AcceptItem;
import io.github.qa.foundry.application.proposal.command.AcceptItemHandler;
import io.github.qa.foundry.application.proposal.command.ApproveProposal;
import io.github.qa.foundry.application.proposal.command.ApproveProposalHandler;
import io.github.qa.foundry.application.proposal.query.DownloadExamplesArchive;
import io.github.qa.foundry.application.proposal.query.DownloadExamplesArchiveHandler;
import io.github.qa.foundry.application.proposal.query.ExamplesArchive;
import io.github.qa.foundry.application.proposal.query.RetrieveProposal;
import io.github.qa.foundry.application.proposal.query.RetrieveProposalHandler;
import io.github.qa.foundry.domain.proposal.ItemName;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.shared.OperationKey;
import jakarta.ws.rs.Consumes;
import jakarta.ws.rs.GET;
import jakarta.ws.rs.POST;
import jakarta.ws.rs.Path;
import jakarta.ws.rs.PathParam;
import jakarta.ws.rs.Produces;
import jakarta.ws.rs.core.MediaType;
import java.net.URI;
import java.util.List;
import java.util.UUID;
import org.jboss.resteasy.reactive.RestForm;
import org.jboss.resteasy.reactive.RestResponse;
import org.jboss.resteasy.reactive.multipart.FileUpload;

/**
 * Proposals of examples: generate them from a contract, review, accept, approve
 * and download them.
 */
@Path("/api/proposals")
@Produces(MediaType.APPLICATION_JSON)
public class ProposalResource {
   private final GenerateExamplesHandler generateExamples;
   private final RetrieveProposalHandler retrieveProposal;
   private final AcceptItemHandler acceptItem;
   private final ApproveProposalHandler approveProposal;
   private final DownloadExamplesArchiveHandler downloadArchive;
   private final CallerTeamSpace caller;
   private final GenerateExamplesFromScenariosHandler generateFromScenarios;
   private final TraceScenariosHandler traceScenarios;

   public ProposalResource(GenerateExamplesHandler generateExamples, RetrieveProposalHandler retrieveProposal,
         AcceptItemHandler acceptItem, ApproveProposalHandler approveProposal,
         DownloadExamplesArchiveHandler downloadArchive, CallerTeamSpace caller,
         GenerateExamplesFromScenariosHandler generateFromScenarios, TraceScenariosHandler traceScenarios) {
      this.caller = caller;
      this.generateFromScenarios = generateFromScenarios;
      this.traceScenarios = traceScenarios;
      this.generateExamples = generateExamples;
      this.retrieveProposal = retrieveProposal;
      this.acceptItem = acceptItem;
      this.approveProposal = approveProposal;
      this.downloadArchive = downloadArchive;
   }

   @POST
   @Consumes(MediaType.MULTIPART_FORM_DATA)
   public RestResponse<ProposalView> generate(@RestForm("contract") FileUpload contract) {
      String proposalId = UUID.randomUUID().toString();
      generateExamples
            .handle(new GenerateExamples(proposalId, caller.teamSpaceId(), ContractUpload.document(contract)));
      return RestResponse.ResponseBuilder.<ProposalView>created(URI.create("/api/proposals/" + proposalId))
            .entity(review(new ProposalId(proposalId))).build();
   }

   /**
    * Generates the examples the uploaded {@code .feature} files produce, linked by
    * the team's {@code .foundry/mappings.yaml} or their tags (E1.3), and answers
    * the proposal with the coverage of the scenarios. Each feature is named by its
    * repository path: the {@code featurePaths} field of the same rank, else its
    * file name.
    */
   @POST
   @Path("scenarios")
   @Consumes(MediaType.MULTIPART_FORM_DATA)
   public RestResponse<ScenarioProposalView> generateFromScenarios(@RestForm("contract") FileUpload contract,
         @RestForm("features") List<FileUpload> features, @RestForm("featurePaths") List<String> featurePaths) {
      String proposalId = UUID.randomUUID().toString();
      ContractDocument document = ContractUpload.document(contract);
      List<FeatureDocument> featureDocuments = FeatureUpload.documents(features, featurePaths);
      generateFromScenarios
            .handle(new GenerateExamplesFromScenarios(proposalId, caller.teamSpaceId(), document, featureDocuments));
      ScenarioCoverage coverage = traceScenarios
            .handle(new TraceScenarios(caller.teamSpaceId(), document, featureDocuments));
      return RestResponse.ResponseBuilder.<ScenarioProposalView>created(URI.create("/api/proposals/" + proposalId))
            .entity(new ScenarioProposalView(review(new ProposalId(proposalId)),
                  ScenarioProposalView.CoverageView.of(coverage)))
            .build();
   }

   @GET
   @Path("{id}")
   public ProposalView retrieve(@PathParam("id") String id) {
      return review(new ProposalId(id));
   }

   @POST
   @Path("{id}/items/accept")
   @Consumes(MediaType.APPLICATION_JSON)
   public ProposalView accept(@PathParam("id") String id, ItemDecision decision) {
      ProposalId proposalId = new ProposalId(id);
      acceptItem.handle(new AcceptItem(proposalId, caller.teamSpaceId(),
            new ReviewItemKey(new OperationKey(decision.operation()), new ItemName(decision.itemName()))));
      return review(proposalId);
   }

   @POST
   @Path("{id}/approval")
   public ProposalView approve(@PathParam("id") String id) {
      ProposalId proposalId = new ProposalId(id);
      approveProposal.handle(new ApproveProposal(proposalId, caller.teamSpaceId()));
      return review(proposalId);
   }

   @GET
   @Path("{id}/archive")
   @Produces("application/zip")
   public RestResponse<byte[]> download(@PathParam("id") String id) {
      ExamplesArchive archive = downloadArchive
            .handle(new DownloadExamplesArchive(new ProposalId(id), caller.teamSpaceId()));
      return RestResponse.ResponseBuilder.ok(archive.content(), "application/zip")
            .header("Content-Disposition", "attachment; filename=\"" + archive.archiveName().value() + "\"").build();
   }

   private ProposalView review(ProposalId id) {
      return ProposalView.of(retrieveProposal.handle(new RetrieveProposal(id, caller.teamSpaceId())));
   }
}
