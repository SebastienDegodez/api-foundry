package io.github.qa.foundry.app.workflows;

import io.github.qa.foundry.app.proposal.ProposalView;
import io.github.qa.foundry.app.shared.CallerTeamSpace;
import io.github.qa.foundry.app.shared.ContractUpload;
import io.github.qa.foundry.app.shared.Messages;
import io.github.qa.foundry.app.shared.Refusal;
import io.github.qa.foundry.application.design.command.ArazzoExamples;
import io.github.qa.foundry.application.design.command.GenerateArazzoExamples;
import io.github.qa.foundry.application.design.command.GenerateArazzoExamplesHandler;
import io.github.qa.foundry.application.design.port.ArazzoNotReadable;
import io.github.qa.foundry.application.proposal.query.RetrieveProposal;
import io.github.qa.foundry.application.proposal.query.RetrieveProposalHandler;
import io.github.qa.foundry.domain.proposal.ProposalId;
import jakarta.ws.rs.Consumes;
import jakarta.ws.rs.POST;
import jakarta.ws.rs.Path;
import jakarta.ws.rs.Produces;
import jakarta.ws.rs.core.HttpHeaders;
import jakarta.ws.rs.core.MediaType;
import java.net.URI;
import java.util.UUID;
import org.jboss.resteasy.reactive.RestForm;
import org.jboss.resteasy.reactive.RestResponse;
import org.jboss.resteasy.reactive.multipart.FileUpload;
import org.jboss.resteasy.reactive.server.ServerExceptionMapper;

/**
 * The examples of the steps of an existing Arazzo document of the caller's team
 * space (E3.8; Workflows screen, « Complete the examples »): multipart
 * {@code contract} and {@code arazzo}. Answers {@code 201} with what each step
 * was given and the proposal of the new examples when one is submitted,
 * {@code 200} with what each step was given when none is new. Translates the
 * request into the use case's input; the rules live in Test design.
 */
@Path("/api/workflows/arazzo-examples")
public class ArazzoExamplesResource {
   private final GenerateArazzoExamplesHandler generate;
   private final RetrieveProposalHandler retrieveProposal;
   private final CallerTeamSpace caller;
   private final HttpHeaders headers;

   public ArazzoExamplesResource(GenerateArazzoExamplesHandler generate, RetrieveProposalHandler retrieveProposal,
         CallerTeamSpace caller, HttpHeaders headers) {
      this.generate = generate;
      this.retrieveProposal = retrieveProposal;
      this.caller = caller;
      this.headers = headers;
   }

   @POST
   @Consumes(MediaType.MULTIPART_FORM_DATA)
   @Produces(MediaType.APPLICATION_JSON)
   public RestResponse<ArazzoExamplesView> complete(@RestForm("contract") FileUpload contract,
         @RestForm("arazzo") FileUpload arazzo) {
      String proposalId = UUID.randomUUID().toString();
      ArazzoExamples examples = generate.handle(new GenerateArazzoExamples(proposalId, caller.teamSpaceId(),
            ContractUpload.document(contract), ArazzoUpload.document(arazzo)));
      if (!examples.submitted()) {
         return RestResponse.ok(new ArazzoExamplesView(examples, null));
      }
      ProposalView proposal = ProposalView.of(
            retrieveProposal.handle(new RetrieveProposal(new ProposalId(proposalId), caller.teamSpaceId())), headers);
      return RestResponse.ResponseBuilder.<ArazzoExamplesView>created(URI.create("/api/proposals/" + proposalId))
            .entity(new ArazzoExamplesView(examples, proposal)).build();
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> arazzoNotReadable(ArazzoNotReadable refusal, HttpHeaders headers) {
      return RestResponse.ResponseBuilder.<Refusal>create(422).entity(
            Messages.refusal(headers, "ArazzoNotReadable", refusal.document(), String.join(" · ", refusal.findings())))
            .type(MediaType.APPLICATION_JSON_TYPE).build();
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> arazzoFileMissing(ArazzoFileMissing refusal, HttpHeaders headers) {
      return RestResponse.ResponseBuilder.<Refusal>create(400).entity(Messages.refusal(headers, "ArazzoFileMissing"))
            .type(MediaType.APPLICATION_JSON_TYPE).build();
   }
}
