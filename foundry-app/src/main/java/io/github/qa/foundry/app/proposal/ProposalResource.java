package io.github.qa.foundry.app.proposal;

import io.github.qa.foundry.app.shared.ContractUpload;
import io.github.qa.foundry.app.shared.TeamSpaces;
import io.github.qa.foundry.application.design.command.GenerateExamples;
import io.github.qa.foundry.application.design.command.GenerateExamplesHandler;
import io.github.qa.foundry.application.proposal.query.RetrieveProposal;
import io.github.qa.foundry.application.proposal.query.RetrieveProposalHandler;
import io.github.qa.foundry.domain.proposal.ProposalId;
import jakarta.ws.rs.Consumes;
import jakarta.ws.rs.GET;
import jakarta.ws.rs.POST;
import jakarta.ws.rs.Path;
import jakarta.ws.rs.PathParam;
import jakarta.ws.rs.Produces;
import jakarta.ws.rs.core.MediaType;
import java.net.URI;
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

   public ProposalResource(GenerateExamplesHandler generateExamples, RetrieveProposalHandler retrieveProposal) {
      this.generateExamples = generateExamples;
      this.retrieveProposal = retrieveProposal;
   }

   @POST
   @Consumes(MediaType.MULTIPART_FORM_DATA)
   public RestResponse<ProposalView> generate(@RestForm("contract") FileUpload contract) {
      String proposalId = UUID.randomUUID().toString();
      generateExamples.handle(new GenerateExamples(proposalId, TeamSpaces.DEFAULT, ContractUpload.document(contract)));
      return RestResponse.ResponseBuilder.<ProposalView>created(URI.create("/api/proposals/" + proposalId))
            .entity(review(new ProposalId(proposalId))).build();
   }

   @GET
   @Path("{id}")
   public ProposalView retrieve(@PathParam("id") String id) {
      return review(new ProposalId(id));
   }

   private ProposalView review(ProposalId id) {
      return ProposalView.of(retrieveProposal.handle(new RetrieveProposal(id, TeamSpaces.DEFAULT)));
   }
}
