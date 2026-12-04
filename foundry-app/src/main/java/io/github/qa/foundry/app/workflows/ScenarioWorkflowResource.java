package io.github.qa.foundry.app.workflows;

import io.github.qa.foundry.app.shared.CallerTeamSpace;
import io.github.qa.foundry.app.shared.ContractUpload;
import io.github.qa.foundry.app.shared.FeatureUpload;
import io.github.qa.foundry.app.shared.Messages;
import io.github.qa.foundry.app.shared.Refusal;
import io.github.qa.foundry.application.proposal.query.DownloadScenarioWorkflow;
import io.github.qa.foundry.application.proposal.query.DownloadScenarioWorkflowHandler;
import io.github.qa.foundry.application.proposal.query.PreviewScenarioWorkflows;
import io.github.qa.foundry.application.proposal.query.PreviewScenarioWorkflowsHandler;
import io.github.qa.foundry.application.proposal.query.ScenarioWorkflowFile;
import io.github.qa.foundry.application.proposal.query.ScenarioWorkflowOutdated;
import io.github.qa.foundry.application.proposal.query.ScenarioWorkflowsPreview;
import jakarta.ws.rs.BadRequestException;
import jakarta.ws.rs.Consumes;
import jakarta.ws.rs.POST;
import jakarta.ws.rs.Path;
import jakarta.ws.rs.Produces;
import jakarta.ws.rs.core.HttpHeaders;
import jakarta.ws.rs.core.MediaType;
import java.util.List;
import java.util.Optional;
import org.jboss.resteasy.reactive.RestForm;
import org.jboss.resteasy.reactive.RestResponse;
import org.jboss.resteasy.reactive.multipart.FileUpload;
import org.jboss.resteasy.reactive.server.ServerExceptionMapper;

/**
 * The Arazzo workflows built from the Gherkin scenarios of the caller's team
 * space (E3.1 to E3.4; Workflows screen, « Build from Gherkin »): previewed
 * with the checks of E1.10, then downloaded with the digest of that preview,
 * rebuilt from the same uploads, so that a workflow that changed since is never
 * delivered. Multipart {@code contract}, {@code features} and
 * {@code featurePaths} (the repository path of each feature, at the same rank).
 * Translates the request into the use cases' inputs; the rules live in Test
 * design and Proposal and decision.
 */
@Path("/api/workflows/scenarios")
public class ScenarioWorkflowResource {
   private static final String YAML = "application/yaml";

   private final PreviewScenarioWorkflowsHandler preview;
   private final DownloadScenarioWorkflowHandler download;
   private final CallerTeamSpace caller;

   public ScenarioWorkflowResource(PreviewScenarioWorkflowsHandler preview, DownloadScenarioWorkflowHandler download,
         CallerTeamSpace caller) {
      this.preview = preview;
      this.download = download;
      this.caller = caller;
   }

   @POST
   @Consumes(MediaType.MULTIPART_FORM_DATA)
   @Produces(MediaType.APPLICATION_JSON)
   public ScenarioWorkflowsPreview preview(@RestForm("contract") FileUpload contract,
         @RestForm("features") List<FileUpload> features, @RestForm("featurePaths") List<String> featurePaths) {
      return preview.handle(new PreviewScenarioWorkflows(caller.teamSpaceId(), ContractUpload.document(contract),
            FeatureUpload.documents(features, featurePaths)));
   }

   @POST
   @Path("file")
   @Consumes(MediaType.MULTIPART_FORM_DATA)
   @Produces({YAML, MediaType.APPLICATION_JSON})
   public RestResponse<String> file(@RestForm("contract") FileUpload contract,
         @RestForm("features") List<FileUpload> features, @RestForm("featurePaths") List<String> featurePaths,
         @RestForm("scenario") String scenario, @RestForm("previewed") String previewed) {
      ScenarioWorkflowFile file = download.handle(new DownloadScenarioWorkflow(caller.teamSpaceId(),
            ContractUpload.document(contract), FeatureUpload.documents(features, featurePaths),
            required(scenario, "scenario"), required(previewed, "previewed")));
      return RestResponse.ResponseBuilder.ok(file.content(), YAML)
            .header("Content-Disposition", "attachment; filename=\"" + file.name() + "\"").build();
   }

   private static String required(String value, String name) {
      return Optional.ofNullable(value).filter(text -> !text.isBlank())
            .orElseThrow(() -> new BadRequestException(name + " is required"));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> scenarioWorkflowOutdated(ScenarioWorkflowOutdated refusal, HttpHeaders headers) {
      return RestResponse.ResponseBuilder.<Refusal>create(409)
            .entity(Messages.refusal(headers, "ScenarioWorkflowOutdated", refusal.scenario()))
            .type(MediaType.APPLICATION_JSON_TYPE).build();
   }
}
