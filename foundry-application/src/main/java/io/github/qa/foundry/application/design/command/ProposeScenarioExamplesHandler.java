package io.github.qa.foundry.application.design.command;

import io.github.qa.foundry.application.design.api.ApiChangeRights;
import io.github.qa.foundry.application.design.query.ScenarioFileBounds;

/**
 * Handles {@link GenerateExamplesFromScenarios} (E1.3) under the bounds of the
 * feature files ({@link ScenarioFileBounds}, checked first) and the API
 * ownership rule: refused with {@code ApiOwnedByAnotherTeam} when Microcks
 * holds the API of the contract and another team owns it
 * ({@link ApiChangeRights}); generated otherwise.
 */
public final class ProposeScenarioExamplesHandler {
   private final ApiChangeRights rights;
   private final GenerateExamplesFromScenariosHandler generateExamples;

   public ProposeScenarioExamplesHandler(ApiChangeRights rights,
         GenerateExamplesFromScenariosHandler generateExamples) {
      this.rights = rights;
      this.generateExamples = generateExamples;
   }

   public void handle(GenerateExamplesFromScenarios command) {
      ScenarioFileBounds.bounded(command.features());
      rights.requireChangeOf(command.teamSpaceId(), command.contract());
      generateExamples.handle(command);
   }
}
