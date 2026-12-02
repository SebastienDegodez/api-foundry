package io.github.qa.foundry.app.firstlaunch;

import io.quarkus.test.junit.QuarkusTestProfile;
import java.util.Map;

/**
 * Foundry with a writable team spaces directory, for the first launch (E5.6):
 * the administrator bound the GitHub owner {@code payments} to
 * {@code payments-team} and {@code claims} to {@code claims-team} (§11
 * Isolation), and set the GitHub App's installation link.
 */
public class FirstLaunchProfile implements QuarkusTestProfile {
   static final String INSTALL_URL = "https://github.com/apps/microcks-foundry/installations/new";

   @Override
   public Map<String, String> getConfigOverrides() {
      return Map.of("foundry.team-spaces.directory", TeamSpacesDirectory.DIRECTORY.toString(),
            "foundry.github.team-bindings", "payments-team=payments/*,claims-team=claims/*",
            "foundry.github-app.install-url", INSTALL_URL);
   }
}
