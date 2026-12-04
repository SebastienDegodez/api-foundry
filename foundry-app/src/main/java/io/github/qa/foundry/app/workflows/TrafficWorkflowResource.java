package io.github.qa.foundry.app.workflows;

import io.github.qa.foundry.app.shared.CallerTeamSpace;
import io.github.qa.foundry.app.shared.ContractUpload;
import io.github.qa.foundry.app.shared.Messages;
import io.github.qa.foundry.app.shared.Refusal;
import io.github.qa.foundry.application.design.api.CorrelationView;
import io.github.qa.foundry.application.proposal.query.DownloadTrafficWorkflow;
import io.github.qa.foundry.application.proposal.query.DownloadTrafficWorkflowHandler;
import io.github.qa.foundry.application.proposal.query.PreviewTrafficWorkflows;
import io.github.qa.foundry.application.proposal.query.PreviewTrafficWorkflowsHandler;
import io.github.qa.foundry.application.proposal.query.ScenarioWorkflowFile;
import io.github.qa.foundry.application.proposal.query.ScenarioWorkflowOutdated;
import io.github.qa.foundry.application.proposal.query.TrafficWorkflowsPreview;
import io.github.qa.foundry.domain.design.CorrelationHeaderInvalid;
import jakarta.ws.rs.BadRequestException;
import jakarta.ws.rs.Consumes;
import jakarta.ws.rs.POST;
import jakarta.ws.rs.Path;
import jakarta.ws.rs.Produces;
import jakarta.ws.rs.core.HttpHeaders;
import jakarta.ws.rs.core.MediaType;
import java.util.Optional;
import org.jboss.resteasy.reactive.RestForm;
import org.jboss.resteasy.reactive.RestResponse;
import org.jboss.resteasy.reactive.multipart.FileUpload;
import org.jboss.resteasy.reactive.server.ServerExceptionMapper;

/**
 * The Arazzo workflows built from the journeys the caller's team space's
 * traffic correlates (E3.1, §14 H9; Workflows screen, « Build from traffic »
 * and zone 4): previewed with the checks of E1.10, then downloaded with the
 * digest of that preview, rebuilt from the same inputs. Multipart
 * {@code contract}, {@code header} (the correlation header, the default when
 * blank) and {@code traceFallback} ({@code true} unless {@code false}); the
 * download adds {@code workflow} (the workflow's id) and {@code previewed}.
 * Translates the request into the use cases' inputs; the rules live in Test
 * design and Proposal and decision.
 */
@Path("/api/workflows/traffic")
public class TrafficWorkflowResource {
   private static final String YAML = "application/yaml";

   private final PreviewTrafficWorkflowsHandler preview;
   private final DownloadTrafficWorkflowHandler download;
   private final CallerTeamSpace caller;

   public TrafficWorkflowResource(PreviewTrafficWorkflowsHandler preview, DownloadTrafficWorkflowHandler download,
         CallerTeamSpace caller) {
      this.preview = preview;
      this.download = download;
      this.caller = caller;
   }

   @POST
   @Consumes(MediaType.MULTIPART_FORM_DATA)
   @Produces(MediaType.APPLICATION_JSON)
   public TrafficWorkflowsPreview preview(@RestForm("contract") FileUpload contract, @RestForm("header") String header,
         @RestForm("traceFallback") String traceFallback) {
      return preview.handle(new PreviewTrafficWorkflows(caller.teamSpaceId(), ContractUpload.document(contract),
            correlation(header, traceFallback)));
   }

   @POST
   @Path("file")
   @Consumes(MediaType.MULTIPART_FORM_DATA)
   @Produces({YAML, MediaType.APPLICATION_JSON})
   public RestResponse<String> file(@RestForm("contract") FileUpload contract, @RestForm("header") String header,
         @RestForm("traceFallback") String traceFallback, @RestForm("workflow") String workflow,
         @RestForm("previewed") String previewed) {
      ScenarioWorkflowFile file = download.handle(new DownloadTrafficWorkflow(caller.teamSpaceId(),
            ContractUpload.document(contract), correlation(header, traceFallback), required(workflow, "workflow"),
            required(previewed, "previewed")));
      return RestResponse.ResponseBuilder.ok(file.content(), YAML)
            .header("Content-Disposition", "attachment; filename=\"" + file.name() + "\"").build();
   }

   private static CorrelationView correlation(String header, String traceFallback) {
      return new CorrelationView(Optional.ofNullable(header).orElse(""), !"false".equalsIgnoreCase(traceFallback));
   }

   private static String required(String value, String name) {
      return Optional.ofNullable(value).filter(text -> !text.isBlank())
            .orElseThrow(() -> new BadRequestException(name + " is required"));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> correlationHeaderInvalid(CorrelationHeaderInvalid refusal, HttpHeaders headers) {
      return RestResponse.ResponseBuilder.<Refusal>create(400)
            .entity(Messages.refusal(headers, "CorrelationHeaderInvalid")).type(MediaType.APPLICATION_JSON_TYPE)
            .build();
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> trafficWorkflowOutdated(ScenarioWorkflowOutdated refusal, HttpHeaders headers) {
      return RestResponse.ResponseBuilder.<Refusal>create(409)
            .entity(Messages.refusal(headers, "ScenarioWorkflowOutdated", refusal.workflowId()))
            .type(MediaType.APPLICATION_JSON_TYPE).build();
   }
}
