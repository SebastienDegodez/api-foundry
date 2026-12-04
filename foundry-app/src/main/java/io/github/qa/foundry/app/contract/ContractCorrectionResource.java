package io.github.qa.foundry.app.contract;

import io.github.qa.foundry.app.proposal.CallerReviewer;
import io.github.qa.foundry.app.shared.CallerTeamSpace;
import io.github.qa.foundry.app.shared.Messages;
import io.github.qa.foundry.app.shared.Refusal;
import io.github.qa.foundry.application.contract.api.ContractNoLongerFound;
import io.github.qa.foundry.application.contract.port.ContractNotReadable;
import io.github.qa.foundry.application.contract.query.ContractAuditNotFound;
import io.github.qa.foundry.application.contract.query.ContractIsSecondarySource;
import io.github.qa.foundry.application.proposal.command.ContractCorrectionEmpty;
import io.github.qa.foundry.application.proposal.command.ContractCorrectionOutdated;
import io.github.qa.foundry.application.proposal.command.ContractNotInRepository;
import io.github.qa.foundry.application.proposal.command.OpenContractCorrectionPullRequest;
import io.github.qa.foundry.application.proposal.command.OpenContractCorrectionPullRequestHandler;
import io.github.qa.foundry.application.proposal.port.OpenedPullRequest;
import io.github.qa.foundry.application.proposal.query.ContractCorrectionPreview;
import io.github.qa.foundry.application.proposal.query.PreviewContractCorrection;
import io.github.qa.foundry.application.proposal.query.PreviewContractCorrectionHandler;
import jakarta.ws.rs.GET;
import jakarta.ws.rs.POST;
import jakarta.ws.rs.Path;
import jakarta.ws.rs.Produces;
import jakarta.ws.rs.QueryParam;
import jakarta.ws.rs.core.HttpHeaders;
import jakarta.ws.rs.core.MediaType;
import org.jboss.resteasy.reactive.RestResponse;
import org.jboss.resteasy.reactive.server.ServerExceptionMapper;

/**
 * The corrected version of an audited contract of the caller's team space
 * (E1.9, E1.15; PRD §19, Audit des contrats, zone 4): its preview, the pull
 * request it would open, and that pull request opened onto the repository the
 * contract was read from, its primary source (E2.4). Nothing is written but
 * that pull request, and only when the person opens it, holding the patch her
 * preview showed: the request names its digest, and a correction that changed
 * since is refused. Translates the request into the use cases' inputs; the
 * rules live in Contract governance and in Proposal and decision.
 */
@Path("/api/audits/correction")
@Produces(MediaType.APPLICATION_JSON)
public class ContractCorrectionResource {
   private final PreviewContractCorrectionHandler preview;
   private final OpenContractCorrectionPullRequestHandler openPullRequest;
   private final CallerTeamSpace caller;
   private final CallerReviewer reviewer;

   public ContractCorrectionResource(PreviewContractCorrectionHandler preview,
         OpenContractCorrectionPullRequestHandler openPullRequest, CallerTeamSpace caller, CallerReviewer reviewer) {
      this.preview = preview;
      this.openPullRequest = openPullRequest;
      this.caller = caller;
      this.reviewer = reviewer;
   }

   @GET
   public ContractCorrectionPreview preview(@QueryParam("contract") String contract) {
      return preview
            .handle(new PreviewContractCorrection(caller.teamSpaceId(), String.valueOf(contract), reviewer.reviewer()));
   }

   @POST
   @Path("pull-request")
   public RestResponse<OpenedPullRequestView> open(@QueryParam("contract") String contract,
         @QueryParam("digest") String digest) {
      OpenedPullRequest opened = openPullRequest.handle(new OpenContractCorrectionPullRequest(caller.teamSpaceId(),
            String.valueOf(contract), String.valueOf(digest), reviewer.reviewer()));
      return RestResponse.ResponseBuilder.<OpenedPullRequestView>created(opened.address())
            .entity(new OpenedPullRequestView(opened.address().toString(), opened.branch().value())).build();
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> contractAuditNotFound(ContractAuditNotFound refusal, HttpHeaders headers) {
      return answer(404, Messages.refusal(headers, "ContractAuditNotFound", refusal.contract()));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> contractIsSecondarySource(ContractIsSecondarySource refusal, HttpHeaders headers) {
      return answer(409, Messages.refusal(headers, "ContractIsSecondarySource", refusal.contract(), refusal.primary()));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> contractNoLongerFound(ContractNoLongerFound refusal, HttpHeaders headers) {
      return answer(404, Messages.refusal(headers, "ContractNoLongerFound", refusal.contract()));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> contractNotReadable(ContractNotReadable refusal, HttpHeaders headers) {
      return answer(422, Messages.refusal(headers, "ContractNotReadable"));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> contractNotInRepository(ContractNotInRepository refusal, HttpHeaders headers) {
      return answer(409, Messages.refusal(headers, "ContractNotInRepository", refusal.contract()));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> contractCorrectionEmpty(ContractCorrectionEmpty refusal, HttpHeaders headers) {
      return answer(409, Messages.refusal(headers, "ContractCorrectionEmpty", refusal.contract()));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> contractCorrectionOutdated(ContractCorrectionOutdated refusal, HttpHeaders headers) {
      return answer(409, Messages.refusal(headers, "ContractCorrectionOutdated", refusal.contract()));
   }

   private static RestResponse<Refusal> answer(int status, Refusal refusal) {
      return RestResponse.ResponseBuilder.<Refusal>create(status).entity(refusal).type(MediaType.APPLICATION_JSON_TYPE)
            .build();
   }

   /** The pull request opened, as JSON: its address and its branch. */
   public record OpenedPullRequestView(String address, String branch) {
   }
}
