package io.github.qa.foundry.app.languages;

import io.quarkus.test.junit.QuarkusTestProfile;
import java.util.Map;

/**
 * The default team space set to write its pull requests in French, as
 * {@code prLanguage: fr} will in its {@code .foundry/config.yaml} (story #32).
 */
public class FrenchTeamSpace implements QuarkusTestProfile {
   @Override
   public Map<String, String> getConfigOverrides() {
      return Map.of("foundry.pull-request.language", "fr");
   }
}
