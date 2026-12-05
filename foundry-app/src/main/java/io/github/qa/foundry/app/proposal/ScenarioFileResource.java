package io.github.qa.foundry.app.proposal;

import io.github.qa.foundry.app.shared.CallerTeamSpace;
import io.github.qa.foundry.app.shared.FeatureUpload;
import io.github.qa.foundry.application.design.query.CheckScenarioFile;
import io.github.qa.foundry.application.design.query.CheckScenarioFileHandler;
import io.github.qa.foundry.application.design.query.ScenarioFileBounds;
import io.github.qa.foundry.application.design.query.ScenarioFileTooLong;
import io.github.qa.foundry.application.design.query.ScenarioFileWithoutScenario;
import io.github.qa.foundry.domain.design.FeatureDocument;
import jakarta.ws.rs.Consumes;
import jakarta.ws.rs.POST;
import jakarta.ws.rs.Path;
import jakarta.ws.rs.Produces;
import jakarta.ws.rs.core.MediaType;
import java.util.List;
import java.util.stream.Stream;
import org.jboss.resteasy.reactive.RestForm;
import org.jboss.resteasy.reactive.multipart.FileUpload;

/**
 * Step 2 of Generate (PRD §19 Générer zone 5, E1.3): one attached feature file
 * checked against the chosen contract, an uploaded file ({@code contract}) or
 * an API Microcks imported ({@code name}, {@code version}), before it is sent
 * with a generation. The file is named by {@code featurePath}, else its file
 * name. Refused, each naming the file: more bytes than four times the longest
 * file allows, read unread ({@code ScenarioFileTooLong}, 413), not UTF-8 text
 * ({@code ScenarioFileNotText}, 422), blank or holding no scenario
 * ({@code ScenarioFileWithoutScenario}, 422); no file is a bad request
 * ({@code ScenarioFileMissing}, 400). Stores nothing.
 */
@Path("/api/proposals/scenarios/check")
@Produces(MediaType.APPLICATION_JSON)
public class ScenarioFileResource {
   private static final long MOST_BYTES = 4L * ScenarioFileBounds.LONGEST_FILE;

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
      FeatureDocument document = document(feature, featurePath);
      return ScenarioFileView.of(checkScenarioFile
            .handle(new CheckScenarioFile(caller.teamSpaceId(), contracts.of(contract, name, version), document)));
   }

   private static FeatureDocument document(FileUpload feature, String featurePath) {
      if (feature == null) {
         throw new ScenarioFileMissing();
      }
      String path = Stream.of(featurePath, feature.fileName()).filter(text -> text != null && !text.isBlank())
            .findFirst().orElse("feature-1");
      if (feature.size() > MOST_BYTES) {
         throw new ScenarioFileTooLong(path, ScenarioFileBounds.LONGEST_FILE);
      }
      FeatureUpload.Read read = FeatureUpload.read(List.of(feature), List.of(path));
      if (read.unread() > 0) {
         throw new ScenarioFileNotText(path);
      }
      return read.documents().stream().findFirst().orElseThrow(() -> new ScenarioFileWithoutScenario(path));
   }
}
