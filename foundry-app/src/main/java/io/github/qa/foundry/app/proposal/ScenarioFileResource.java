package io.github.qa.foundry.app.proposal;

import io.github.qa.foundry.app.shared.CallerTeamSpace;
import io.github.qa.foundry.app.shared.ContractUpload;
import io.github.qa.foundry.app.shared.FeatureUpload;
import io.github.qa.foundry.application.design.query.CheckScenarioFile;
import io.github.qa.foundry.application.design.query.CheckScenarioFileHandler;
import jakarta.ws.rs.Consumes;
import jakarta.ws.rs.POST;
import jakarta.ws.rs.Path;
import jakarta.ws.rs.Produces;
import jakarta.ws.rs.core.MediaType;
import java.util.List;
import org.jboss.resteasy.reactive.RestForm;
import org.jboss.resteasy.reactive.multipart.FileUpload;

/**
 * Step 2 of Generate (PRD §19 Générer zone 5, E1.3): one attached feature file
 * checked against the chosen contract before it is sent with a generation.
 */
@Path("/api/proposals/scenarios/check")
@Produces(MediaType.APPLICATION_JSON)
public class ScenarioFileResource {
   private final CheckScenarioFileHandler checkScenarioFile;
   private final CallerTeamSpace caller;

   public ScenarioFileResource(CheckScenarioFileHandler checkScenarioFile, CallerTeamSpace caller) {
      this.checkScenarioFile = checkScenarioFile;
      this.caller = caller;
   }

   @POST
   @Consumes(MediaType.MULTIPART_FORM_DATA)
   public ScenarioFileView check(@RestForm("contract") FileUpload contract, @RestForm("feature") FileUpload feature,
         @RestForm("featurePath") String featurePath) {
      return ScenarioFileView
            .of(checkScenarioFile.handle(new CheckScenarioFile(caller.teamSpaceId(), ContractUpload.document(contract),
                  FeatureUpload.documents(List.of(feature), List.of(featurePath)).getFirst())));
   }
}
