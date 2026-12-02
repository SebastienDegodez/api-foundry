package io.github.qa.foundry.app.firstlaunch;

import io.github.qa.foundry.app.github.GitHubSimulation;
import io.quarkus.test.junit.QuarkusTestProfile;
import java.util.List;

/**
 * Foundry stand-alone as Nadia meets it (E5.6, PRD H12): signed in with OIDC
 * against Keycloak in a container, GitHub simulated by Microcks, and a writable
 * team spaces directory.
 */
public class StandaloneProfile extends FirstLaunchProfile {
   @Override
   public List<TestResourceEntry> testResources() {
      return List.of(new TestResourceEntry(KeycloakSignIn.class), new TestResourceEntry(GitHubSimulation.class));
   }
}
