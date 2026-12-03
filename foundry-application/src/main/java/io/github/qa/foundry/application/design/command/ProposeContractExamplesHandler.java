package io.github.qa.foundry.application.design.command;

import io.github.qa.foundry.application.design.api.ApiChangeRights;

/**
 * Handles {@link GenerateExamples} for a contract the team brings (an uploaded
 * file, E1.1) under the API ownership rule: refused with
 * {@code ApiOwnedByAnotherTeam} when Microcks holds that API and another team
 * owns it ({@link ApiChangeRights}); generated otherwise.
 */
public final class ProposeContractExamplesHandler {
   private final ApiChangeRights rights;
   private final GenerateExamplesHandler generateExamples;

   public ProposeContractExamplesHandler(ApiChangeRights rights, GenerateExamplesHandler generateExamples) {
      this.rights = rights;
      this.generateExamples = generateExamples;
   }

   public void handle(GenerateExamples command) {
      rights.requireChangeOf(command.teamSpaceId(), command.contract());
      generateExamples.handle(command);
   }
}
