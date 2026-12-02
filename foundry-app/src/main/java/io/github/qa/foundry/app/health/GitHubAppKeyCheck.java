package io.github.qa.foundry.app.health;

import io.github.qa.foundry.infrastructure.githubapp.GitHubAppPrivateKeyFile;
import jakarta.enterprise.context.ApplicationScoped;
import java.nio.file.Path;
import java.util.Optional;
import org.eclipse.microprofile.config.inject.ConfigProperty;
import org.eclipse.microprofile.health.HealthCheck;
import org.eclipse.microprofile.health.HealthCheckResponse;
import org.eclipse.microprofile.health.HealthCheckResponseBuilder;
import org.eclipse.microprofile.health.Readiness;

/**
 * Readiness: Foundry serves only once the GitHub App key it is given, mounted
 * from an existing Secret, can be read (NFR-005). Reports the path, never the
 * content. Without a configured key, Foundry is ready.
 */
@Readiness
@ApplicationScoped
public class GitHubAppKeyCheck implements HealthCheck {
   private final Optional<String> keyPath;

   GitHubAppKeyCheck(@ConfigProperty(name = "foundry.github-app.private-key-path") Optional<String> keyPath) {
      this.keyPath = keyPath;
   }

   @Override
   public HealthCheckResponse call() {
      HealthCheckResponseBuilder check = HealthCheckResponse.named("github-app-key");
      if (keyPath.isEmpty()) {
         return check.up().withData("configured", false).build();
      }
      String path = keyPath.get();
      boolean readable = new GitHubAppPrivateKeyFile(Path.of(path)).readable();
      return check.status(readable).withData("path", path).build();
   }
}
