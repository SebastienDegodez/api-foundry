package io.github.qa.foundry.infrastructure.microcks;

import java.io.IOException;
import java.io.UncheckedIOException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.Optional;

/**
 * The read-only service account Foundry reads Microcks with: a Keycloak client
 * of Microcks' realm, used with the client-credentials grant when Keycloak
 * protects Microcks. The secret is empty for a Microcks without Keycloak.
 */
public record MicrocksServiceAccount(String clientId, String clientSecret) {
   /**
    * The account whose secret is the content of a file mounted from an existing
    * Kubernetes Secret; without a file, an empty secret.
    */
   public static MicrocksServiceAccount withSecretFile(String clientId, Optional<Path> secretFile) {
      return new MicrocksServiceAccount(clientId, secretFile.map(MicrocksServiceAccount::read).orElse(""));
   }

   private static String read(Path file) {
      try {
         return Files.readString(file).strip();
      } catch (IOException e) {
         // The path only: never the content.
         throw new UncheckedIOException("Cannot read the Microcks client secret file " + file, e);
      }
   }
}
