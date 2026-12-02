package io.github.qa.foundry.app.proposal;

import io.github.qa.foundry.app.shared.CallerTeamSpace;
import io.github.qa.foundry.application.design.command.GenerateExamples;
import io.github.qa.foundry.application.design.command.GenerateExamplesHandler;
import io.github.qa.foundry.application.design.query.RetrieveImportedContract;
import io.github.qa.foundry.application.design.query.RetrieveImportedContractHandler;
import io.github.qa.foundry.application.proposal.query.RetrieveProposal;
import io.github.qa.foundry.application.proposal.query.RetrieveProposalHandler;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.Technique;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import jakarta.ws.rs.Consumes;
import jakarta.ws.rs.POST;
import jakarta.ws.rs.Path;
import jakarta.ws.rs.Produces;
import jakarta.ws.rs.core.Context;
import jakarta.ws.rs.core.HttpHeaders;
import jakarta.ws.rs.core.MediaType;
import java.net.URI;
import java.util.List;
import java.util.Optional;
import java.util.UUID;
import org.jboss.resteasy.reactive.RestForm;
import org.jboss.resteasy.reactive.RestResponse;

/**
 * Generates the examples of an API Microcks has imported (E1.1): its contract
 * is read from Microcks, then generated from like an uploaded file, in the
 * caller's team space.
 */
@Path("/api/proposals/microcks")
@Produces(MediaType.APPLICATION_JSON)
public class MicrocksProposalResource {
   private final RetrieveImportedContractHandler retrieveImportedContract;
   private final GenerateExamplesHandler generateExamples;
   private final RetrieveProposalHandler retrieveProposal;
   private final CallerTeamSpace caller;
   @Context
   HttpHeaders headers;

   public MicrocksProposalResource(RetrieveImportedContractHandler retrieveImportedContract,
         GenerateExamplesHandler generateExamples, RetrieveProposalHandler retrieveProposal, CallerTeamSpace caller) {
      this.retrieveImportedContract = retrieveImportedContract;
      this.generateExamples = generateExamples;
      this.retrieveProposal = retrieveProposal;
      this.caller = caller;
   }

   @POST
   @Consumes({MediaType.MULTIPART_FORM_DATA, MediaType.APPLICATION_FORM_URLENCODED})
   public RestResponse<ProposalView> generate(@RestForm("name") String name, @RestForm("version") String version,
         @RestForm("technique") List<String> techniques) {
      String proposalId = UUID.randomUUID().toString();
      ProposalId id = new ProposalId(proposalId);
      ContractDocument contract = retrieveImportedContract
            .handle(new RetrieveImportedContract(ApiIdentity.of(name, version)));
      generateExamples.handle(new GenerateExamples(proposalId, caller.teamSpaceId(), contract,
            Optional.ofNullable(techniques).orElse(List.of()).stream().map(Technique::withText).toList()));
      return RestResponse.ResponseBuilder.<ProposalView>created(URI.create("/api/proposals/" + proposalId))
            .entity(ProposalView.of(retrieveProposal.handle(new RetrieveProposal(id, caller.teamSpaceId())), headers))
            .build();
   }
}
