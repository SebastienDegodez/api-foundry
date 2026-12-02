package io.github.qa.foundry.app.security;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.smallrye.config.PropertiesConfigSource;
import io.smallrye.config.SmallRyeConfig;
import io.smallrye.config.SmallRyeConfigBuilder;
import java.io.IOException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.HashMap;
import java.util.Map;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.io.TempDir;

/** The OIDC client secret comes from a mounted file, never from the values. */
class OidcClientSecretFileTest {
   private static final String SECRET = "quarkus.oidc.credentials.secret";

   @TempDir
   Path dir;

   @Test
   void theMountedFileGivesTheClientSecretOverApplicationProperties() throws IOException {
      Path file = Files.writeString(dir.resolve("client-secret"), "s3cr3t-value\n");

      SmallRyeConfig config = config(Map.of("foundry.oidc.client-secret-path", file.toString(), SECRET, ""));

      assertEquals("s3cr3t-value", config.getConfigValue(SECRET).getValue());
   }

   @Test
   void anEnvironmentVariableStillWinsOverTheFile() throws IOException {
      Path file = Files.writeString(dir.resolve("client-secret"), "from-file");
      Map<String, String> environment = Map.of(SECRET, "from-environment");

      SmallRyeConfig config = new SmallRyeConfigBuilder()
            .withSources(new PropertiesConfigSource(Map.of("foundry.oidc.client-secret-path", file.toString()),
                  "application", 250))
            .withSources(new PropertiesConfigSource(environment, "environment", 300))
            .withSources(new OidcClientSecretFile()).build();

      assertEquals("from-environment", config.getConfigValue(SECRET).getValue());
   }

   @Test
   void withoutAPathNothingIsAdded() {
      Map<String, String> properties = new HashMap<>();
      properties.put("foundry.oidc.client-secret-path", " ");

      SmallRyeConfig config = config(properties);

      assertFalse(config.getOptionalValue(SECRET, String.class).isPresent());
      assertTrue(config(Map.of()).getOptionalValue(SECRET, String.class).isEmpty());
   }

   @Test
   void anUnreadableFileStopsTheStartWithItsPathButNotItsContent() {
      Path missing = dir.resolve("missing");

      RuntimeException error = assertThrows(RuntimeException.class,
            () -> config(Map.of("foundry.oidc.client-secret-path", missing.toString())));

      assertTrue(String.valueOf(error.getMessage()).contains(missing.toString())
            || String.valueOf(error.getCause()).contains(missing.toString()), error::toString);
   }

   private static SmallRyeConfig config(Map<String, String> properties) {
      return new SmallRyeConfigBuilder().withSources(new PropertiesConfigSource(properties, "application", 250))
            .withSources(new OidcClientSecretFile()).build();
   }
}
