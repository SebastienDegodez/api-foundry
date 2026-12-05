package io.github.qa.foundry.app.proposal;

import io.github.qa.foundry.application.design.command.ProposeRepositoryContractExamples;
import io.github.qa.foundry.application.design.command.ProposeRepositoryContractExamplesHandler;
import io.github.qa.foundry.app.shared.CallerTeamSpace;
import io.github.qa.foundry.application.proposal.query.RetrieveProposal;
import io.github.qa.foundry.application.proposal.query.RetrieveProposalHandler;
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
 * repository (E1.1), like an uploaded file, in the caller's team space; a
 * repository an administrator bound to another team is refused (API ownership
 * rule).
 */
@Path("/api/proposals/repository")
@Produces(MediaType.APPLICATION_JSON)
public class RepositoryProposalResource {
   private final ProposeRepositoryContractExamplesHandler proposeExamples;
   private final RetrieveProposalHandler retrieveProposal;
   private final CallerTeamSpace caller;
   @Context
   HttpHeaders headers;

   public RepositoryProposalResource(ProposeRepositoryContractExamplesHandler proposeExamples,
         RetrieveProposalHandler retrieveProposal, CallerTeamSpace caller) {
      this.proposeExamples = proposeExamples;
      this.retrieveProposal = retrieveProposal;
      this.caller = caller;
   }

   @POST
   @Consumes({MediaType.MULTIPART_FORM_DATA, MediaType.APPLICATION_FORM_URLENCODED})
   public RestResponse<ProposalView> generate(@RestForm("forge") @DefaultValue("github") String forge,
         @RestForm("repository") String repository, @RestForm("branch") String branch, @RestForm("path") String path,
         @RestForm("technique") List<String> techniques, @RestForm("regenerateAi") boolean regenerateAi) {
      String proposalId = UUID.randomUUID().toString();
      proposeExamples.handle(new ProposeRepositoryContractExamples(proposalId, caller.teamSpaceId(),
            ContractLocation.of(Forge.named(forge), repository, branch, path),
            Optional.ofNullable(techniques).orElse(List.of()).stream().map(Technique::withText).toList(),
            AiRegenerationForm.of(regenerateAi)));
      return RestResponse.ResponseBuilder.<ProposalView>created(URI.create("/api/proposals/" + proposalId))
            .entity(ProposalView.of(
                  retrieveProposal.handle(new RetrieveProposal(new ProposalId(proposalId), caller.teamSpaceId())),
                  headers))
            .build();
   }
}
