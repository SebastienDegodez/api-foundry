package io.github.qa.foundry.app.teamcontext;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.RepositoryLocationInvalid;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.NullAndEmptySource;
import org.junit.jupiter.params.provider.ValueSource;

class SetupChoicesTest {
   @ParameterizedTest
   @NullAndEmptySource
   @ValueSource(strings = {"  "})
   void theFirstLaunchChoosesGitHubWhenNoForgeIsSent(String forge) {
      assertEquals(Forge.GITHUB, new SetupChoices(forge, "payments/order-api", null, null, null).chosenForge());
   }

   @Test
   void theFirstLaunchMayChooseAzureDevOps() {
      assertEquals(Forge.AZURE_DEVOPS,
            new SetupChoices("azure-devops", "contoso/Payments/order-api", null, null, null).chosenForge());
      assertEquals(Forge.AZURE_DEVOPS, SetupChoices.forgeNamed("azure-devops"));
   }

   @Test
   void anUnknownForgeIsRefused() {
      assertThrows(RepositoryLocationInvalid.class, () -> SetupChoices.forgeNamed("gitlab"));
   }
}
