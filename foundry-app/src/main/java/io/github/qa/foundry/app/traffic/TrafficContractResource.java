package io.github.qa.foundry.app.traffic;

import io.github.qa.foundry.app.shared.CallerTeamSpace;
import io.github.qa.foundry.app.shared.Messages;
import io.github.qa.foundry.app.shared.Refusal;
import io.github.qa.foundry.application.design.api.TrafficFlowBound;
import io.github.qa.foundry.application.design.api.TrafficFlowNotFound;
import io.github.qa.foundry.application.proposal.query.DownloadTrafficContract;
import io.github.qa.foundry.application.proposal.query.DownloadTrafficContractHandler;
import io.github.qa.foundry.application.proposal.query.PreviewTrafficContract;
import io.github.qa.foundry.application.proposal.query.PreviewTrafficContractHandler;
import io.github.qa.foundry.application.proposal.query.TrafficContractEmpty;
import io.github.qa.foundry.application.proposal.query.TrafficContractFile;
import io.github.qa.foundry.application.proposal.query.TrafficContractOutdated;
import io.github.qa.foundry.application.proposal.query.TrafficContractPreview;
import jakarta.ws.rs.BadRequestException;
import jakarta.ws.rs.GET;
import jakarta.ws.rs.Path;
import jakarta.ws.rs.Produces;
import jakarta.ws.rs.QueryParam;
import jakarta.ws.rs.core.HttpHeaders;
import jakarta.ws.rs.core.MediaType;
import java.util.Optional;
import java.util.OptionalInt;
import org.jboss.resteasy.reactive.RestResponse;
import org.jboss.resteasy.reactive.server.ServerExceptionMapper;

/**
 * The OpenAPI consolidated from the traffic of a flow of the caller's team
 * space that has no contract (E2.4; Generate screen, zone 1, « Contract from
 * traffic »): previewed with the checks of E1.10, then downloaded with the
 * digest of that preview and the number of calls it read ({@code until}), so
 * that calls received since never change the file. Translates the request into
 * the use cases' inputs; the rules live in Test design and Proposal and
 * decision.
 */
@Path("/api/traffic/contracts")
public class TrafficContractResource {
   private static final String YAML = "application/yaml";

   private final PreviewTrafficContractHandler preview;
   private final DownloadTrafficContractHandler download;
   private final CallerTeamSpace caller;

   public TrafficContractResource(PreviewTrafficContractHandler preview, DownloadTrafficContractHandler download,
         CallerTeamSpace caller) {
      this.preview = preview;
      this.download = download;
      this.caller = caller;
   }

   @GET
   @Produces(MediaType.APPLICATION_JSON)
   public TrafficContractPreview preview(@QueryParam("flow") String flow) {
      return preview.handle(new PreviewTrafficContract(caller.teamSpaceId(), required(flow, "flow")));
   }

   @GET
   @Path("/file")
   @Produces({YAML, MediaType.APPLICATION_JSON})
   public RestResponse<String> file(@QueryParam("flow") String flow, @QueryParam("previewed") String previewed,
         @QueryParam("until") Integer until) {
      TrafficContractFile file = download.handle(new DownloadTrafficContract(caller.teamSpaceId(),
            required(flow, "flow"), required(previewed, "previewed"),
            Optional.ofNullable(until).filter(calls -> calls > 0).map(OptionalInt::of).orElse(OptionalInt.empty())));
      return RestResponse.ResponseBuilder.ok(file.content(), YAML)
            .header("Content-Disposition", "attachment; filename=\"" + file.name() + "\"").build();
   }

   private static String required(String value, String name) {
      return Optional.ofNullable(value).filter(text -> !text.isBlank())
            .orElseThrow(() -> new BadRequestException(name + " is required"));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> trafficFlowNotFound(TrafficFlowNotFound refusal, HttpHeaders headers) {
      return answer(404, Messages.refusal(headers, "TrafficFlowNotFound", refusal.flow()));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> trafficFlowBound(TrafficFlowBound refusal, HttpHeaders headers) {
      return answer(409, Messages.refusal(headers, "TrafficFlowBound", refusal.flow(), refusal.api().displayName()));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> trafficContractOutdated(TrafficContractOutdated refusal, HttpHeaders headers) {
      return answer(409, Messages.refusal(headers, "TrafficContractOutdated", refusal.flow()));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> trafficContractEmpty(TrafficContractEmpty refusal, HttpHeaders headers) {
      return answer(409, Messages.refusal(headers, "TrafficContractEmpty", refusal.flow()));
   }

   private static RestResponse<Refusal> answer(int status, Refusal refusal) {
      return RestResponse.ResponseBuilder.<Refusal>create(status).entity(refusal).type(MediaType.APPLICATION_JSON_TYPE)
            .build();
   }
}
