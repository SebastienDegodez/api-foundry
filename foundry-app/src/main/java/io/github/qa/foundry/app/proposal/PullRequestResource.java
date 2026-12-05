package io.github.qa.foundry.app.proposal;

import io.github.qa.foundry.app.shared.CallerTeamSpace;
import io.github.qa.foundry.application.proposal.command.OpenPullRequest;
import io.github.qa.foundry.application.proposal.command.OpenPullRequestHandler;
import io.github.qa.foundry.application.proposal.port.OpenedPullRequest;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.RepositoryBranch;
import jakarta.ws.rs.Consumes;
import jakarta.ws.rs.POST;
import jakarta.ws.rs.Path;
import jakarta.ws.rs.PathParam;
import jakarta.ws.rs.Produces;
import jakarta.ws.rs.core.MediaType;
import java.util.Optional;
import org.jboss.resteasy.reactive.RestResponse;

/**
 * Opens the pull request of a proposal onto a base branch of a repository
 * (E1.5): the approval first when nobody approved yet, then the branch, the
 * commit and the pull request with the reviewed title and description; the
 * person who opens it is journaled with its address (E1.13).
 */
@Path("/api/proposals/{id}/pull-request")
@Produces(MediaType.APPLICATION_JSON)
public class PullRequestResource {
   private final OpenPullRequestHandler openPullRequest;
   private final CallerTeamSpace caller;
   private final CallerReviewer reviewer;

   public PullRequestResource(OpenPullRequestHandler openPullRequest, CallerTeamSpace caller, CallerReviewer reviewer) {
      this.openPullRequest = openPullRequest;
      this.caller = caller;
      this.reviewer = reviewer;
   }

   @POST
   @Consumes(MediaType.APPLICATION_JSON)
   public RestResponse<OpenedPullRequestView> open(@PathParam("id") String id, PullRequestTarget target) {
      PullRequestTarget onto = Optional.ofNullable(target).orElse(new PullRequestTarget(null, null, null));
      OpenedPullRequest opened = openPullRequest.handle(new OpenPullRequest(
            new ProposalId(id), caller.teamSpaceId(), RepositoryBranch
                  .of(Forge.named(Optional.ofNullable(onto.forge()).orElse("github")), onto.repository(), onto.base()),
            reviewer.reviewer()));
      return RestResponse.ResponseBuilder.<OpenedPullRequestView>created(opened.address())
            .entity(new OpenedPullRequestView(opened.address().toString(), opened.branch().value())).build();
   }

   /**
    * The repository and base branch a person opens the pull request onto, on its
    * forge ({@code github} unless named).
    */
   public record PullRequestTarget(String forge, String repository, String base) {
   }

   /** The pull request opened, as JSON: its address and its branch. */
   public record OpenedPullRequestView(String address, String branch) {
   }
}
