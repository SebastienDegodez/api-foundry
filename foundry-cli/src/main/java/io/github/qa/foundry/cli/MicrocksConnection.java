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
 * How the CLI reads Microcks, as the server does: its address, checked first,
 * and the read-only service account (client id, secret file and, when Keycloak
 * protects Microcks, its token endpoint), read only when Microcks is the
 * source. No address: Microcks is unavailable.
 */
record MicrocksConnection(Optional<URI> address, MicrocksOptions options, Environment environment) {
   private static final Duration TIMEOUT = Duration.ofSeconds(10);

   /** Checks the addresses of Microcks before anything is read. */
   static MicrocksConnection of(Environment environment, MicrocksOptions options) {
      environment.value(options.tokenUrl, "FOUNDRY_MICROCKS_TOKEN_URL")
            .ifPresent(tokenUrl -> HttpAddress.of("--microcks-token-url", tokenUrl));
      return new MicrocksConnection(
            environment.value(options.url, "FOUNDRY_MICROCKS_URL").map(url -> HttpAddress.of("--microcks-url", url)),
            options, environment);
   }

   MicrocksContracts contracts() {
      return address.<MicrocksContracts>map(url -> new MicrocksRestContracts(url, TIMEOUT, reader()))
            .orElseGet(NoMicrocks::new);
   }

   private MicrocksServiceAccount reader() {
      return MicrocksServiceAccount.withSecretFile(
            environment.value(options.tokenUrl, "FOUNDRY_MICROCKS_TOKEN_URL").map(URI::create),
            environment.value(options.clientId, "FOUNDRY_MICROCKS_CLIENT_ID").orElse("foundry-reader"),
            environment.value(options.clientSecretFile, "FOUNDRY_MICROCKS_CLIENT_SECRET_PATH").map(Path::of));
   }
}
