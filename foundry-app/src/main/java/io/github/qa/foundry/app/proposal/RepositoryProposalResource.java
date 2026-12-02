package io.github.qa.foundry.app.proposal;

import io.github.qa.foundry.app.shared.CallerTeamSpace;
import io.github.qa.foundry.application.design.command.GenerateExamples;
import io.github.qa.foundry.application.design.command.GenerateExamplesHandler;
import io.github.qa.foundry.application.design.query.RetrieveRepositoryContract;
import io.github.qa.foundry.application.design.query.RetrieveRepositoryContractHandler;
import io.github.qa.foundry.application.proposal.query.RetrieveProposal;
import io.github.qa.foundry.application.proposal.query.RetrieveProposalHandler;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.ContractLocation;
import io.github.qa.foundry.domain.shared.Forge;
import jakarta.ws.rs.DefaultValue;
import io.github.qa.foundry.domain.design.Technique;
import io.github.qa.foundry.domain.proposal.ProposalId;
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
 * Generates the examples of a contract file read on a branch of a git
 * repository (E1.1), like an uploaded file, in the caller's team space.
 */
@Path("/api/proposals/repository")
@Produces(MediaType.APPLICATION_JSON)
public class RepositoryProposalResource {
   private final RetrieveRepositoryContractHandler retrieveRepositoryContract;
   private final GenerateExamplesHandler generateExamples;
   private final RetrieveProposalHandler retrieveProposal;
   private final CallerTeamSpace caller;
   @Context
   HttpHeaders headers;

   public RepositoryProposalResource(RetrieveRepositoryContractHandler retrieveRepositoryContract,
         GenerateExamplesHandler generateExamples, RetrieveProposalHandler retrieveProposal, CallerTeamSpace caller) {
      this.retrieveRepositoryContract = retrieveRepositoryContract;
      this.generateExamples = generateExamples;
      this.retrieveProposal = retrieveProposal;
      this.caller = caller;
   }

   @POST
   @Consumes({MediaType.MULTIPART_FORM_DATA, MediaType.APPLICATION_FORM_URLENCODED})
   public RestResponse<ProposalView> generate(@RestForm("forge") @DefaultValue("github") String forge,
         @RestForm("repository") String repository, @RestForm("branch") String branch, @RestForm("path") String path,
         @RestForm("technique") List<String> techniques) {
      String proposalId = UUID.randomUUID().toString();
      ContractDocument contract = retrieveRepositoryContract.handle(new RetrieveRepositoryContract(caller.teamSpaceId(),
            ContractLocation.of(Forge.named(forge), repository, branch, path)));
      generateExamples.handle(new GenerateExamples(proposalId, caller.teamSpaceId(), contract,
            Optional.ofNullable(techniques).orElse(List.of()).stream().map(Technique::withText).toList()));
      return RestResponse.ResponseBuilder.<ProposalView>created(URI.create("/api/proposals/" + proposalId))
            .entity(ProposalView.of(
                  retrieveProposal.handle(new RetrieveProposal(new ProposalId(proposalId), caller.teamSpaceId())),
                  headers))
            .build();
   }
}
