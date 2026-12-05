package io.github.qa.foundry.app.traffic;

import io.github.qa.foundry.app.proposal.PreviewDigestMissing;
import io.github.qa.foundry.app.contract.ContractCorrectionResource.OpenedPullRequestView;
import io.github.qa.foundry.app.proposal.CallerReviewer;
import io.github.qa.foundry.app.shared.CallerTeamSpace;
import io.github.qa.foundry.app.shared.Messages;
import io.github.qa.foundry.app.shared.Refusal;
import io.github.qa.foundry.application.design.command.DecideDivergence;
import io.github.qa.foundry.application.design.command.DecideDivergenceHandler;
import io.github.qa.foundry.application.design.command.DivergenceChoiceUnknown;
import io.github.qa.foundry.application.design.command.DivergenceDecisionsFull;
import io.github.qa.foundry.application.design.query.DivergenceFollowUps;
import io.github.qa.foundry.application.design.query.DivergenceNotFound;
import io.github.qa.foundry.application.design.query.DivergenceReference;
import io.github.qa.foundry.application.design.query.FollowUpView;
import io.github.qa.foundry.application.design.query.ListDivergenceFollowUps;
import io.github.qa.foundry.application.design.query.ListDivergenceFollowUpsHandler;
import io.github.qa.foundry.application.design.query.MicrocksServiceNotFound;
import io.github.qa.foundry.application.design.query.MicrocksTestProposal;
import io.github.qa.foundry.application.design.query.ProposeMicrocksTest;
import io.github.qa.foundry.application.design.query.ProposeMicrocksTestHandler;
import io.github.qa.foundry.application.proposal.command.ContractCorrectionEmpty;
import io.github.qa.foundry.application.proposal.command.ContractCorrectionOutdated;
import io.github.qa.foundry.application.proposal.command.ContractNotInRepository;
import io.github.qa.foundry.application.proposal.command.OpenContractUpdatePullRequest;
import io.github.qa.foundry.application.proposal.command.OpenContractUpdatePullRequestHandler;
import io.github.qa.foundry.application.proposal.port.OpenedPullRequest;
import io.github.qa.foundry.application.proposal.query.ContractCorrectionPreview;
import io.github.qa.foundry.application.proposal.query.PreviewContractUpdate;
import io.github.qa.foundry.application.proposal.query.PreviewContractUpdateHandler;
import io.github.qa.foundry.domain.design.Decider;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.OperationKey;
import jakarta.ws.rs.BadRequestException;
import jakarta.ws.rs.Consumes;
import jakarta.ws.rs.GET;
import jakarta.ws.rs.POST;
import jakarta.ws.rs.Path;
import jakarta.ws.rs.Produces;
import jakarta.ws.rs.QueryParam;
import jakarta.ws.rs.core.HttpHeaders;
import jakarta.ws.rs.core.MediaType;
import java.util.Optional;
import java.util.stream.Stream;
import org.jboss.resteasy.reactive.RestResponse;
import org.jboss.resteasy.reactive.server.ServerExceptionMapper;

/**
 * The follow-up of the divergences of the caller's team space (E2.6, E2.10,
 * E2.13; PRD §19, divergence detail zone 5 « Who is right? » and Settings zone
 * 2): each divergence with its treatment, alert and pull request by the team's
 * mode and rules; the caller's decision, journaled under her name; the Microcks
 * test of an operation proposed, never run; and the pull request that updates a
 * contract to its traffic, previewed then opened by the caller. Translates the
 * request into the use cases' inputs; the rules live in Test design, Contract
 * governance and Proposal and decision.
 */
@Path("/api/traffic/divergences")
@Produces(MediaType.APPLICATION_JSON)
public class DivergenceFollowUpResource {
   private final ListDivergenceFollowUpsHandler followUps;
   private final DecideDivergenceHandler decide;
   private final ProposeMicrocksTestHandler proposeTest;
   private final ContractUpdates updates;
   private final CallerTeamSpace caller;
   private final CallerReviewer reviewer;

   public DivergenceFollowUpResource(ListDivergenceFollowUpsHandler followUps, DecideDivergenceHandler decide,
         ProposeMicrocksTestHandler proposeTest, PreviewContractUpdateHandler preview,
         OpenContractUpdatePullRequestHandler openPullRequest, CallerTeamSpace caller, CallerReviewer reviewer) {
      this.followUps = followUps;
      this.decide = decide;
      this.proposeTest = proposeTest;
      this.updates = new ContractUpdates(preview, openPullRequest);
      this.caller = caller;
      this.reviewer = reviewer;
   }

   @GET
   @Path("follow-ups")
   public DivergenceFollowUps followUps() {
      return followUps.handle(new ListDivergenceFollowUps(caller.teamSpaceId()));
   }

   @POST
   @Path("decisions")
   @Consumes(MediaType.APPLICATION_JSON)
   public FollowUpView decide(DivergenceDecisionRequest request) {
      DivergenceDecisionRequest named = Optional.ofNullable(request)
            .filter(complete -> Stream
                  .of(complete.apiName(), complete.apiVersion(), complete.operation(), complete.part(),
                        complete.location(), complete.field(), complete.rule(), complete.choice())
                  .allMatch(value -> value != null))
            .orElseThrow(() -> new BadRequestException(
                  "apiName, apiVersion, operation, part, location, field, rule and choice are required"));
      return decide.handle(new DecideDivergence(caller.teamSpaceId(),
            new DivergenceReference(named.apiName(), named.apiVersion(), named.operation(), named.part(),
                  named.location(), named.field(), named.rule()),
            named.choice(), new Decider(reviewer.reviewer().name())));
   }

   @GET
   @Path("test-proposal")
   public MicrocksTestProposal testProposal(@QueryParam("api") String api, @QueryParam("version") String version,
         @QueryParam("operation") String operation) {
      return proposeTest.handle(new ProposeMicrocksTest(caller.teamSpaceId(), api(api, version),
            new OperationKey(String.valueOf(operation))));
   }

   @GET
   @Path("contract-update")
   public ContractCorrectionPreview contractUpdate(@QueryParam("api") String api,
         @QueryParam("version") String version) {
      return updates.preview()
            .handle(new PreviewContractUpdate(caller.teamSpaceId(), api(api, version), reviewer.reviewer()));
   }

   @POST
   @Path("contract-update/pull-request")
   public RestResponse<OpenedPullRequestView> openContractUpdate(@QueryParam("api") String api,
         @QueryParam("version") String version, @QueryParam("digest") String digest) {
      OpenedPullRequest opened = updates.openPullRequest().handle(new OpenContractUpdatePullRequest(
            caller.teamSpaceId(), api(api, version), PreviewDigestMissing.required(digest), reviewer.reviewer()));
      return RestResponse.ResponseBuilder.<OpenedPullRequestView>created(opened.address())
            .entity(new OpenedPullRequestView(opened.address().toString(), opened.branch().value())).build();
   }

   private static ApiIdentity api(String name, String version) {
      return Optional.ofNullable(name).filter(given -> !given.isBlank())
            .flatMap(given -> Optional.ofNullable(version).filter(named -> !named.isBlank())
                  .map(named -> ApiIdentity.of(given, named)))
            .orElseThrow(() -> new BadRequestException("api and version are required"));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> divergenceNotFound(DivergenceNotFound refusal, HttpHeaders headers) {
      return refused(404, Messages.refusal(headers, "DivergenceNotFound"));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> divergenceChoiceUnknown(DivergenceChoiceUnknown refusal, HttpHeaders headers) {
      return refused(400, Messages.refusal(headers, "DivergenceChoiceUnknown"));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> divergenceDecisionsFull(DivergenceDecisionsFull refusal, HttpHeaders headers) {
      return refused(409, Messages.refusal(headers, "DivergenceDecisionsFull", refusal.limit()));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> microcksServiceNotFound(MicrocksServiceNotFound refusal, HttpHeaders headers) {
      return refused(404, Messages.refusal(headers, "MicrocksServiceNotFound", refusal.api()));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> contractNotInRepository(ContractNotInRepository refusal, HttpHeaders headers) {
      return refused(409, Messages.refusal(headers, "ContractNotInRepository", refusal.contract()));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> contractCorrectionEmpty(ContractCorrectionEmpty refusal, HttpHeaders headers) {
      return refused(409, Messages.refusal(headers, "ContractCorrectionEmpty", refusal.contract()));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> contractCorrectionOutdated(ContractCorrectionOutdated refusal, HttpHeaders headers) {
      return refused(409, Messages.refusal(headers, "ContractCorrectionOutdated", refusal.contract()));
   }

   private static RestResponse<Refusal> refused(int status, Refusal refusal) {
      return RestResponse.ResponseBuilder.<Refusal>create(status).entity(refusal).type(MediaType.APPLICATION_JSON_TYPE)
            .build();
   }

   /** The preview of a contract update and the pull request it opens. */
   private record ContractUpdates(PreviewContractUpdateHandler preview,
         OpenContractUpdatePullRequestHandler openPullRequest) {
   }
}
