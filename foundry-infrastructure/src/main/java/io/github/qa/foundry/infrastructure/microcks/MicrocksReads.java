package io.github.qa.foundry.infrastructure.microcks;

import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import io.github.qa.foundry.application.design.port.MicrocksUnavailable;
import java.io.IOException;
import java.net.URI;
import java.net.URLEncoder;
import java.net.http.HttpClient;
import java.net.http.HttpRequest;
import java.net.http.HttpResponse;
import java.nio.charset.StandardCharsets;
import java.time.Duration;
import java.time.Instant;
import java.util.Base64;
import java.util.Optional;

/**
 * The reads Foundry sends to Microcks: {@code GET} requests only, as the
 * read-only service account. Asks Microcks once whether Keycloak protects it
 * ({@code /api/keycloak/config}); when it does, takes a token with the
 * client-credentials grant and keeps it until shortly before it expires. No
 * answer within the timeout, an error status or a refused token is
 * {@link MicrocksUnavailable}.
 */
final class MicrocksReads {
   private static final ObjectMapper JSON = new ObjectMapper();
   private static final Duration EXPIRY_MARGIN = Duration.ofSeconds(30);

   private final HttpClient client;
   private final URI microcks;
   private final Duration timeout;
   private final MicrocksServiceAccount serviceAccount;
   private Optional<URI> tokenEndpoint;
   private String token = "";
   private Instant tokenExpiry = Instant.MIN;

   MicrocksReads(URI microcks, Duration timeout, MicrocksServiceAccount serviceAccount) {
      this.client = HttpClient.newBuilder().connectTimeout(timeout).build();
      this.microcks = microcks;
      this.timeout = timeout;
      this.serviceAccount = serviceAccount;
   }

   /** The JSON answer of a {@code GET} on this Microcks path. */
   JsonNode get(String path) {
      HttpRequest.Builder request = HttpRequest.newBuilder(microcks.resolve(path)).timeout(timeout).GET()
            .header("Accept", "application/json");
      bearer().ifPresent(bearer -> request.header("Authorization", "Bearer " + bearer));
      return send(request.build());
   }

   private synchronized Optional<String> bearer() {
      if (tokenEndpoint == null) {
         tokenEndpoint = keycloakTokenEndpoint();
      }
      if (tokenEndpoint.isEmpty()) {
         return Optional.empty();
      }
      if (Instant.now().isAfter(tokenExpiry)) {
         renewToken(tokenEndpoint.get());
      }
      return Optional.of(token);
   }

   private Optional<URI> keycloakTokenEndpoint() {
      JsonNode config = send(
            HttpRequest.newBuilder(microcks.resolve("/api/keycloak/config")).timeout(timeout).GET().build());
      if (!config.path("enabled").asBoolean(false)) {
         return Optional.empty();
      }
      String server = config.path("auth-server-url").asText().replaceAll("/+$", "");
      String realm = URLEncoder.encode(config.path("realm").asText(), StandardCharsets.UTF_8);
      return Optional.of(URI.create(server + "/realms/" + realm + "/protocol/openid-connect/token"));
   }

   private void renewToken(URI endpoint) {
      String credentials = Base64.getEncoder().encodeToString(
            (serviceAccount.clientId() + ":" + serviceAccount.clientSecret()).getBytes(StandardCharsets.UTF_8));
      JsonNode answer = send(HttpRequest.newBuilder(endpoint).timeout(timeout)
            .header("Authorization", "Basic " + credentials).header("Content-Type", "application/x-www-form-urlencoded")
            .POST(HttpRequest.BodyPublishers.ofString("grant_type=client_credentials")).build());
      token = answer.path("access_token").asText();
      tokenExpiry = Instant.now().plusSeconds(answer.path("expires_in").asLong(60)).minus(EXPIRY_MARGIN);
   }

   private JsonNode send(HttpRequest request) {
      try {
         HttpResponse<String> response = client.send(request, HttpResponse.BodyHandlers.ofString());
         if (response.statusCode() < 200 || response.statusCode() >= 300) {
            throw new MicrocksUnavailable();
         }
         return JSON.readTree(response.body());
      } catch (IOException unreachable) {
         throw new MicrocksUnavailable(unreachable);
      } catch (InterruptedException interrupted) {
         Thread.currentThread().interrupt();
         throw new MicrocksUnavailable(interrupted);
      }
   }
}
