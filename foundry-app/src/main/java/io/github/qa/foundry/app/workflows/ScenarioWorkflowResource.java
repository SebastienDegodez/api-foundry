package io.github.qa.foundry.app.workflows;

import io.github.qa.foundry.app.shared.CallerTeamSpace;
import io.github.qa.foundry.app.shared.ContractUpload;
import io.github.qa.foundry.app.shared.FeatureUpload;
import io.github.qa.foundry.app.shared.Messages;
import io.github.qa.foundry.app.shared.Refusal;
import io.github.qa.foundry.application.design.api.ScenarioWorkflows;
import io.github.qa.foundry.application.design.api.ScenarioWorkflows.UnreadView;
import io.github.qa.foundry.application.proposal.query.ContractLinksFile;
import io.github.qa.foundry.application.proposal.query.ContractLinksOutdated;
import io.github.qa.foundry.application.proposal.query.DownloadContractLinks;
import io.github.qa.foundry.application.proposal.query.DownloadContractLinksHandler;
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
import java.util.stream.Stream;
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
 * {@code featurePaths} (the repository path of each feature, at the same rank);
 * the download adds {@code workflow} (the workflow's id) and {@code previewed}.
 * A feature file that is not UTF-8 text is counted {@code feature}, unread.
 * {@code POST …/contract} takes the same uploads and {@code previewed}: the
 * contract with the links deduced from traffic added, as previewed (E3.7).
 * Translates the request into the use cases' inputs; the rules live in Test
 * design and Proposal and decision.
 */
@Path("/api/workflows/scenarios")
public class ScenarioWorkflowResource {
   private static final String YAML = "application/yaml";
   private static final String FEATURE = "feature";

   private final PreviewScenarioWorkflowsHandler preview;
   private final DownloadScenarioWorkflowHandler download;
   private final DownloadContractLinksHandler contractLinks;
   private final CallerTeamSpace caller;

   public ScenarioWorkflowResource(PreviewScenarioWorkflowsHandler preview, DownloadScenarioWorkflowHandler download,
         DownloadContractLinksHandler contractLinks, CallerTeamSpace caller) {
      this.preview = preview;
      this.download = download;
      this.contractLinks = contractLinks;
      this.caller = caller;
   }

   @POST
   @Consumes(MediaType.MULTIPART_FORM_DATA)
   @Produces(MediaType.APPLICATION_JSON)
   public ScenarioWorkflowsPreview preview(@RestForm("contract") FileUpload contract,
         @RestForm("features") List<FileUpload> features, @RestForm("featurePaths") List<String> featurePaths) {
      FeatureUpload.Read read = FeatureUpload.read(features, featurePaths);
      ScenarioWorkflowsPreview previewed = preview.handle(
            new PreviewScenarioWorkflows(caller.teamSpaceId(), ContractUpload.document(contract), read.documents()));
      return new ScenarioWorkflowsPreview(
            new ScenarioWorkflows(previewed.workflows().workflows(),
                  unread(previewed.workflows().unread(), read.unread()), previewed.workflows().deducedLinks()),
            previewed.deliveries(), previewed.links());
   }

   /** The feature files not read here added to those the use case counted. */
   private static List<UnreadView> unread(List<UnreadView> counted, int unreadFiles) {
      int features = unreadFiles
            + counted.stream().filter(unread -> unread.kind().equals(FEATURE)).mapToInt(UnreadView::count).sum();
      return Stream.concat(Stream.of(new UnreadView(FEATURE, features)).filter(unread -> unread.count() > 0),
            counted.stream().filter(unread -> !unread.kind().equals(FEATURE))).toList();
   }

   @POST
   @Path("file")
   @Consumes(MediaType.MULTIPART_FORM_DATA)
   @Produces({YAML, MediaType.APPLICATION_JSON})
   public RestResponse<String> file(@RestForm("contract") FileUpload contract,
         @RestForm("features") List<FileUpload> features, @RestForm("featurePaths") List<String> featurePaths,
         @RestForm("workflow") String workflow, @RestForm("previewed") String previewed) {
      ScenarioWorkflowFile file = download.handle(new DownloadScenarioWorkflow(caller.teamSpaceId(),
            ContractUpload.document(contract), FeatureUpload.documents(features, featurePaths),
            required(workflow, "workflow"), required(previewed, "previewed")));
      return RestResponse.ResponseBuilder.ok(file.content(), YAML)
            .header("Content-Disposition", "attachment; filename=\"" + file.name() + "\"").build();
   }

   /**
    * The contract with the links deduced from traffic added, as previewed (E3.7):
    * the same uploads and {@code previewed}, the digest of the patched contract.
    */
   @POST
   @Path("contract")
   @Consumes(MediaType.MULTIPART_FORM_DATA)
   @Produces({YAML, MediaType.APPLICATION_JSON})
   public RestResponse<String> contract(@RestForm("contract") FileUpload contract,
         @RestForm("features") List<FileUpload> features, @RestForm("featurePaths") List<String> featurePaths,
         @RestForm("previewed") String previewed) {
      ContractLinksFile file = contractLinks
            .handle(new DownloadContractLinks(caller.teamSpaceId(), ContractUpload.document(contract),
                  FeatureUpload.documents(features, featurePaths), required(previewed, "previewed")));
      return RestResponse.ResponseBuilder.ok(file.content(), YAML)
            .header("Content-Disposition", "attachment; filename=\"" + file.name() + "\"").build();
   }

   private static String required(String value, String name) {
      return Optional.ofNullable(value).filter(text -> !text.isBlank())
            .orElseThrow(() -> new BadRequestException(name + " is required"));
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> contractLinksOutdated(ContractLinksOutdated refusal, HttpHeaders headers) {
      return RestResponse.ResponseBuilder.<Refusal>create(409)
            .entity(Messages.refusal(headers, "ContractLinksOutdated", refusal.contract()))
            .type(MediaType.APPLICATION_JSON_TYPE).build();
   }

   @ServerExceptionMapper
   public RestResponse<Refusal> scenarioWorkflowOutdated(ScenarioWorkflowOutdated refusal, HttpHeaders headers) {
      return RestResponse.ResponseBuilder.<Refusal>create(409)
            .entity(Messages.refusal(headers, "ScenarioWorkflowOutdated", refusal.workflowId()))
            .type(MediaType.APPLICATION_JSON_TYPE).build();
   }
}
