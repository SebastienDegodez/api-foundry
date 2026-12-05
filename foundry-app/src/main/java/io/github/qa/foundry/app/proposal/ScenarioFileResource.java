package io.github.qa.foundry.app.proposal;

import io.github.qa.foundry.app.shared.CallerTeamSpace;
import io.github.qa.foundry.application.design.query.CheckScenarioFile;
import io.github.qa.foundry.application.design.query.CheckScenarioFileHandler;
import io.github.qa.foundry.domain.design.FeatureDocument;
import jakarta.ws.rs.Consumes;
import jakarta.ws.rs.POST;
import jakarta.ws.rs.Path;
import jakarta.ws.rs.Produces;
import jakarta.ws.rs.core.MediaType;
import org.jboss.resteasy.reactive.RestForm;
import org.jboss.resteasy.reactive.multipart.FileUpload;

/**
 * Step 2 of Generate (PRD §19 Générer zone 5, E1.3): one attached feature file
 * checked against the chosen contract, an uploaded file ({@code contract}) or
 * an API Microcks imported ({@code name}, {@code version}), before it is sent
 * with a generation. The file is named by {@code featurePath}, else its file
 * name. Refused, each naming the file: more bytes than four times the longest
 * file allows, refused unread ({@code ScenarioFileTooLong}, 413), not UTF-8
 * text ({@code ScenarioFileNotText}, 422), blank or holding no scenario
 * ({@code ScenarioFileWithoutScenario}, 422); no file is a bad request
 * ({@code ScenarioFileMissing}, 400). Stores nothing.
 */
@Path("/api/proposals/scenarios/check")
@Produces(MediaType.APPLICATION_JSON)
public class ScenarioFileResource {
   private final CheckScenarioFileHandler checkScenarioFile;
   private final ScenarioContracts contracts;
   private final CallerTeamSpace caller;

   public ScenarioFileResource(CheckScenarioFileHandler checkScenarioFile, ScenarioContracts contracts,
         CallerTeamSpace caller) {
      this.checkScenarioFile = checkScenarioFile;
      this.contracts = contracts;
      this.caller = caller;
   }

   @POST
   @Consumes(MediaType.MULTIPART_FORM_DATA)
   public ScenarioFileView check(@RestForm("contract") FileUpload contract, @RestForm("name") String name,
         @RestForm("version") String version, @RestForm("feature") FileUpload feature,
         @RestForm("featurePath") String featurePath) {
      FeatureDocument document = ScenarioUploads.document(feature, featurePath);
      return ScenarioFileView.of(checkScenarioFile
            .handle(new CheckScenarioFile(caller.teamSpaceId(), contracts.toRead(contract, name, version), document)));
   }
}
