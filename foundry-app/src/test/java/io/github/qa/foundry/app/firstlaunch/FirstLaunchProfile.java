package io.github.qa.foundry.app.firstlaunch;

import io.quarkus.test.junit.QuarkusTestProfile;
import java.util.Map;

/**
 * Foundry with a writable team spaces directory, for the first launch (E5.6).
 */
public class FirstLaunchProfile implements QuarkusTestProfile {
   @Override
   public Map<String, String> getConfigOverrides() {
      return Map.of("foundry.team-spaces.directory", TeamSpacesDirectory.DIRECTORY.toString());
   }
}
