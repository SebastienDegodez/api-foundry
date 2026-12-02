package io.github.qa.foundry.app.security;

import io.smallrye.config.ConfigSourceContext;
import io.smallrye.config.ConfigSourceFactory;
import io.smallrye.config.ConfigValue;
import io.smallrye.config.PropertiesConfigSource;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.List;
import java.util.Map;
import java.util.OptionalInt;
import org.eclipse.microprofile.config.spi.ConfigSource;

/**
 * Gives quarkus-oidc the client secret of Foundry from a file mounted from an
 * existing Kubernetes Secret (PRD H12, §11 Déploiement): the secret value never
 * goes through the Helm values nor an environment variable, only the file path
 * {@value #PATH_PROPERTY} does. Without that path, it adds nothing.
 */
public class OidcClientSecretFile implements ConfigSourceFactory {
   static final String PATH_PROPERTY = "foundry.oidc.client-secret-path";
   static final String SECRET_PROPERTY = "quarkus.oidc.credentials.secret";
   // Above application.properties (250), below environment variables (300).
   static final int ORDINAL = 275;

   @Override
   public Iterable<ConfigSource> getConfigSources(ConfigSourceContext context) {
      ConfigValue path = context.getValue(PATH_PROPERTY);
      if (path == null || path.getValue() == null || path.getValue().isBlank()) {
         return List.of();
      }
      String secret = read(Path.of(path.getValue().strip()));
      return List.of(new PropertiesConfigSource(Map.of(SECRET_PROPERTY, secret), "oidc-client-secret-file", ORDINAL));
   }

   private static String read(Path file) {
      try {
         return Files.readString(file).strip();
      } catch (IOException e) {
         // The path only: never the content.
         throw new UncheckedIOException("Cannot read the OIDC client secret file " + file, e);
      }
   }
}
