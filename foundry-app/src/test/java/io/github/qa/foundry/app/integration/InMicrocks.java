package io.github.qa.foundry.app.integration;

import io.quarkus.test.junit.QuarkusTestProfile;
import java.util.List;

/**
 * Foundry as Microcks' module (E5.6): OIDC on Microcks' realm instead of the
 * test identities, Microcks' origin allowed to call it.
 */
public class InMicrocks implements QuarkusTestProfile {

   @Override
   public List<TestResourceEntry> testResources() {
      return List.of(new TestResourceEntry(MicrocksHost.class));
   }
}
