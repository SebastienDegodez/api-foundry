package io.github.qa.foundry.infrastructure.microcks;

import java.io.IOException;
import java.io.UncheckedIOException;
import java.net.URI;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.Optional;
import java.util.Set;

/**
 * The read-only service account Foundry reads Microcks with: a client of
 * Microcks' Keycloak realm, used with the client-credentials grant at the token
 * endpoint Foundry is configured with. Foundry never takes that endpoint from
 * Microcks: a Microcks that is not the expected one could otherwise make
 * Foundry send its secret anywhere. Without a token endpoint, Foundry reads a
 * Microcks without Keycloak anonymously.
 *
 * <p>
 * A secret only travels over HTTPS; plain HTTP is accepted on the loopback
 * interface only (a Keycloak in a test container).
 */
public record MicrocksServiceAccount(Optional<URI> tokenEndpoint, String clientId, String clientSecret) {
   private static final Set<String> LOOPBACK = Set.of("localhost", "127.0.0.1", "[::1]", "::1");

   public MicrocksServiceAccount {
      if (tokenEndpoint.isPresent() && !clientSecret.isEmpty() && !secure(tokenEndpoint.get())) {
         throw new IllegalArgumentException(
               "The Microcks token endpoint must use https to receive the client secret: " + tokenEndpoint.get());
      }
   }

   /** No token: a Microcks without Keycloak. */
   public static MicrocksServiceAccount anonymous() {
      return new MicrocksServiceAccount(Optional.empty(), "", "");
   }

   /**
    * The account whose secret is the content of a file mounted from an existing
    * Kubernetes Secret; without a file, an empty secret.
    */
   public static MicrocksServiceAccount withSecretFile(Optional<URI> tokenEndpoint, String clientId,
         Optional<Path> secretFile) {
      return new MicrocksServiceAccount(tokenEndpoint, clientId,
            secretFile.map(MicrocksServiceAccount::read).orElse(""));
   }

   /** Never the secret: only whether there is one. */
   @Override
   public String toString() {
      return "MicrocksServiceAccount[tokenEndpoint=" + tokenEndpoint + ", clientId=" + clientId + ", clientSecret="
            + (clientSecret.isEmpty() ? "" : "****") + "]";
   }

   private static boolean secure(URI endpoint) {
      return "https".equalsIgnoreCase(endpoint.getScheme())
            || "http".equalsIgnoreCase(endpoint.getScheme()) && LOOPBACK.contains(endpoint.getHost());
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
