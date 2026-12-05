package io.github.qa.foundry.app.proposal;

import io.github.qa.foundry.app.shared.ContractUpload;
import io.github.qa.foundry.app.shared.CallerTeamSpace;
import io.github.qa.foundry.application.design.command.GenerateExamples;
import io.github.qa.foundry.application.design.command.GenerateExamplesFromScenarios;
import io.github.qa.foundry.application.design.command.ProposeScenarioExamplesHandler;
import io.github.qa.foundry.application.design.command.ProposeContractExamplesHandler;
import io.github.qa.foundry.application.design.query.TraceScenarios;
import io.github.qa.foundry.application.design.query.TraceScenariosHandler;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.FeatureDocument;
import io.github.qa.foundry.domain.design.ScenarioCoverage;
import io.github.qa.foundry.app.shared.Messages;
import io.github.qa.foundry.application.proposal.api.CheckDelivery;
import io.github.qa.foundry.application.proposal.command.EditPullRequestDescription;
import io.github.qa.foundry.application.proposal.query.PreviewDelivery;
import io.github.qa.foundry.application.proposal.command.AcceptItem;
import io.github.qa.foundry.application.proposal.command.AcceptItemHandler;
import io.github.qa.foundry.application.proposal.command.ApproveProposal;
import io.github.qa.foundry.application.proposal.command.ApproveProposalHandler;
import io.github.qa.foundry.application.proposal.command.CorrectItem;
import io.github.qa.foundry.application.proposal.command.CancelAutomaticAcceptance;
import io.github.qa.foundry.application.proposal.command.CancelAutomaticAcceptanceHandler;
import io.github.qa.foundry.application.proposal.command.CorrectItemHandler;
import io.github.qa.foundry.application.proposal.command.RejectItem;
import io.github.qa.foundry.application.proposal.command.RejectItemHandler;
import io.github.qa.foundry.application.proposal.query.DownloadExamplesArchive;
import io.github.qa.foundry.application.proposal.query.DownloadExamplesArchiveHandler;
import io.github.qa.foundry.application.proposal.query.ExamplesArchive;
import io.github.qa.foundry.application.proposal.query.PreparePullRequestDescription;
import io.github.qa.foundry.application.proposal.query.PreparePullRequestDescriptionHandler;
import io.github.qa.foundry.application.proposal.query.RetrieveProposal;
import io.github.qa.foundry.application.proposal.query.RetrieveProposalHandler;
import io.github.qa.foundry.domain.design.Technique;
import io.github.qa.foundry.domain.proposal.Correction;
import io.github.qa.foundry.domain.proposal.ProposalId;
import jakarta.ws.rs.Consumes;
import jakarta.ws.rs.GET;
import jakarta.ws.rs.POST;
import jakarta.ws.rs.PUT;
import jakarta.ws.rs.Path;
import jakarta.ws.rs.PathParam;
import jakarta.ws.rs.Produces;
import jakarta.ws.rs.core.HttpHeaders;
import jakarta.ws.rs.core.MediaType;
import java.net.URI;
import java.util.List;
import java.util.Optional;
import java.util.UUID;
import org.jboss.resteasy.reactive.RestForm;
import org.jboss.resteasy.reactive.RestResponse;
import org.jboss.resteasy.reactive.multipart.FileUpload;

/**
 * Proposals of examples: generate them from a contract, review, accept,
 * correct, reject, approve and download them (E1.5, E5.1).
 */
@Path("/api/proposals")
@Produces(MediaType.APPLICATION_JSON)
public class ProposalResource {
   private final ProposeContractExamplesHandler generateExamples;
   private final RetrieveProposalHandler retrieveProposal;
   private final AcceptItemHandler acceptItem;
   private final ApproveProposalHandler approveProposal;
   private final DownloadExamplesArchiveHandler downloadArchive;
   private final HttpHeaders headers;
   private final PreparePullRequestDescriptionHandler preparePullRequestDescription;
   private final CallerTeamSpace caller;
   private final ProposeScenarioExamplesHandler generateFromScenarios;
   private final TraceScenariosHandler traceScenarios;
   private final RejectItemHandler rejectItem;
   private final CallerReviewer reviewer;
   private final DeliveryHandlers delivery;
   private final CorrectItemHandler correctItem;
   private final CancelAutomaticAcceptanceHandler cancelAcceptance;
   private final ScenarioContracts scenarioContracts;

   public ProposalResource(ProposeContractExamplesHandler generateExamples, RetrieveProposalHandler retrieveProposal,
         AcceptItemHandler acceptItem, ApproveProposalHandler approveProposal,
         DownloadExamplesArchiveHandler downloadArchive,
         PreparePullRequestDescriptionHandler preparePullRequestDescription, CallerTeamSpace caller,
         ProposeScenarioExamplesHandler generateFromScenarios, TraceScenariosHandler traceScenarios,
         RejectItemHandler rejectItem, CorrectItemHandler correctItem, CallerReviewer reviewer,
         DeliveryHandlers delivery, HttpHeaders headers, CancelAutomaticAcceptanceHandler cancelAcceptance,
         ScenarioContracts scenarioContracts) {
      this.scenarioContracts = scenarioContracts;
      this.cancelAcceptance = cancelAcceptance;
      this.delivery = delivery;
      this.correctItem = correctItem;
      this.headers = headers;
      this.rejectItem = rejectItem;
      this.reviewer = reviewer;
      this.caller = caller;
      this.generateFromScenarios = generateFromScenarios;
      this.traceScenarios = traceScenarios;
      this.generateExamples = generateExamples;
      this.retrieveProposal = retrieveProposal;
      this.acceptItem = acceptItem;
      this.approveProposal = approveProposal;
      this.downloadArchive = downloadArchive;
      this.preparePullRequestDescription = preparePullRequestDescription;
   }

   @POST
   @Consumes(MediaType.MULTIPART_FORM_DATA)
   public RestResponse<ProposalView> generate(@RestForm("contract") FileUpload contract,
         @RestForm("technique") List<String> techniques, @RestForm("regenerateAi") boolean regenerateAi) {
      String proposalId = UUID.randomUUID().toString();
      generateExamples.handle(new GenerateExamples(proposalId, caller.teamSpaceId(), ContractUpload.document(contract),
            Optional.ofNullable(techniques).orElse(List.of()).stream().map(Technique::withText).toList(),
            AiRegenerationForm.of(regenerateAi)));
      return RestResponse.ResponseBuilder.<ProposalView>created(URI.create("/api/proposals/" + proposalId))
            .entity(review(new ProposalId(proposalId))).build();
   }

   /**
    * Generates the examples the uploaded {@code .feature} files produce, linked by
    * the team's {@code .foundry/mappings.yaml} or their tags (E1.3), and answers
    * the proposal with the coverage of the scenarios. Each feature is named by its
    * repository path: the {@code featurePaths} field of the same rank, else its
    * file name. The contract is the uploaded file, else the API Microcks imported
    * named by {@code name} and {@code version} (step 2 of Generate, PRD §19). At
    * most 20 feature files of 256 Ki characters each
    * ({@code TooManyScenarioFiles}, {@code ScenarioFileTooLong}, 413). The caller
    * works in a team space they belong to (PRD H12).
    */
   @POST
   @Path("scenarios")
   @Consumes(MediaType.MULTIPART_FORM_DATA)
   public RestResponse<ScenarioProposalView> generateFromScenarios(@RestForm("contract") FileUpload contract,
         @RestForm("name") String name, @RestForm("version") String version,
         @RestForm("features") List<FileUpload> features, @RestForm("featurePaths") List<String> featurePaths) {
      String proposalId = UUID.randomUUID().toString();
      ContractDocument document = scenarioContracts.toChange(caller.teamSpaceId(), contract, name, version);
      List<FeatureDocument> featureDocuments = ScenarioUploads.documents(features, featurePaths);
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
      acceptItem.handle(
            new AcceptItem(proposalId, caller.teamSpaceId(), ItemDecision.keyOf(decision), reviewer.reviewer()));
      return review(proposalId);
   }

   /**
    * The caller rejects one item, with the reason they give (E1.13); the decision
    * is journaled.
    */
   @POST
   @Path("{id}/items/reject")
   @Consumes(MediaType.APPLICATION_JSON)
   public ProposalView reject(@PathParam("id") String id, ItemDecision decision) {
      ProposalId proposalId = new ProposalId(id);
      rejectItem.handle(new RejectItem(proposalId, caller.teamSpaceId(), ItemDecision.keyOf(decision),
            reviewer.reviewer(), decision.decisionReason()));
      return review(proposalId);
   }

   /**
    * The caller cancels the automatic acceptance of one item (E4.3, PRD §11
    * Audit): before approval the item awaits a person again; once approved, a
    * withdrawal proposal is proposed, whose pull request a person opens. The
    * cancellation is journaled; 409 for an item the team rule did not accept.
    */
   @POST
   @Path("{id}/items/cancel-acceptance")
   @Consumes(MediaType.APPLICATION_JSON)
   public CancellationView cancelAcceptance(@PathParam("id") String id, ItemDecision decision) {
      ProposalId proposalId = new ProposalId(id);
      Optional<ProposalId> withdrawal = cancelAcceptance
            .handle(new CancelAutomaticAcceptance(proposalId, caller.teamSpaceId(), ItemDecision.keyOf(decision),
                  reviewer.reviewer(), new ProposalId(UUID.randomUUID().toString())));
      return new CancellationView(review(proposalId), withdrawal.map(ProposalId::value).orElse(null));
   }

   /**
    * The caller corrects one value of an item (E5.1): the item awaits a decision
    * again and the correction is journaled.
    */
   @POST
   @Path("{id}/items/correct")
   @Consumes(MediaType.APPLICATION_JSON)
   public ProposalView correct(@PathParam("id") String id, ItemCorrection correction) {
      ProposalId proposalId = new ProposalId(id);
      Correction corrected = ItemCorrection.of(correction);
      correctItem.handle(new CorrectItem(proposalId, caller.teamSpaceId(), ItemDecision.keyOf(correction.item()),
            reviewer.reviewer(), corrected));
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

   @GET
   @Path("{id}/pull-request-description")
   public PullRequestDescriptionView pullRequestDescription(@PathParam("id") String id) {
      return PullRequestDescriptionView.of(preparePullRequestDescription
            .handle(new PreparePullRequestDescription(new ProposalId(id), caller.teamSpaceId())));
   }

   /**
    * A person rewrites the title and body of the pull request before approval
    * (E1.10); answers the description as it now reads.
    */
   @PUT
   @Path("{id}/pull-request-description")
   @Consumes(MediaType.APPLICATION_JSON)
   public PullRequestDescriptionView editPullRequestDescription(@PathParam("id") String id, PullRequestTextInput text) {
      if (text == null) {
         throw new PullRequestTextMissing();
      }
      delivery.editPullRequestDescription().handle(
            new EditPullRequestDescription(new ProposalId(id), caller.teamSpaceId(), text.title(), text.body()));
      return pullRequestDescription(id);
   }

   /**
    * The preview of what approving the proposal would let out of Foundry, and why
    * (E1.10): files, diff, reason and algorithm of each change, checks.
    */
   @GET
   @Path("{id}/preview")
   public DeliveryPreviewView preview(@PathParam("id") String id) {
      return DeliveryPreviewView.of(
            delivery.previewDelivery().handle(new PreviewDelivery(new ProposalId(id), caller.teamSpaceId())),
            Messages.of(headers));
   }

   /** The checks of E1.10 on the proposal: may it leave Foundry? */
   @GET
   @Path("{id}/checks")
   public DeliveryVerdictView checks(@PathParam("id") String id) {
      return DeliveryVerdictView.of(delivery.checkDelivery().handle(new CheckDelivery(id, caller.teamSpaceId())),
            Messages.of(headers));
   }

   private ProposalView review(ProposalId id) {
      return ProposalView.of(retrieveProposal.handle(new RetrieveProposal(id, caller.teamSpaceId())), headers);
   }
}
