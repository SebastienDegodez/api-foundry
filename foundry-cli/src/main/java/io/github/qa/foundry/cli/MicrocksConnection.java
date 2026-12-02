package io.github.qa.foundry.cli;

import io.github.qa.foundry.application.design.port.MicrocksContracts;
import io.github.qa.foundry.infrastructure.microcks.MicrocksRestContracts;
import io.github.qa.foundry.infrastructure.microcks.MicrocksServiceAccount;
import io.github.qa.foundry.infrastructure.microcks.NoMicrocks;
import java.net.URI;
import java.nio.file.Path;
import java.time.Duration;
import java.util.Optional;

/**
 * How the CLI reads Microcks, as the server does: its address, and the
 * read-only service account (client id, secret file and, when Keycloak protects
 * Microcks, its token endpoint). No address: Microcks is unavailable.
 */
record MicrocksConnection(Optional<String> address, MicrocksServiceAccount reader) {
   private static final Duration TIMEOUT = Duration.ofSeconds(10);

   static MicrocksConnection of(Environment environment, MicrocksOptions options) {
      return new MicrocksConnection(environment.value(options.url, "FOUNDRY_MICROCKS_URL"),
            MicrocksServiceAccount.withSecretFile(
                  environment.value(options.tokenUrl, "FOUNDRY_MICROCKS_TOKEN_URL").map(URI::create),
                  environment.value(options.clientId, "FOUNDRY_MICROCKS_CLIENT_ID").orElse("foundry-reader"),
                  environment.value(options.clientSecretFile, "FOUNDRY_MICROCKS_CLIENT_SECRET_PATH").map(Path::of)));
   }

   MicrocksContracts contracts() {
      return address.<MicrocksContracts>map(url -> new MicrocksRestContracts(URI.create(url), TIMEOUT, reader))
            .orElseGet(NoMicrocks::new);
   }
}
