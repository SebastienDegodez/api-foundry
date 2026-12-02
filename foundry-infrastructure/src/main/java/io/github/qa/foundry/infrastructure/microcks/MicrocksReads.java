package io.github.qa.foundry.infrastructure.microcks;

import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import io.github.qa.foundry.application.design.port.MicrocksUnavailable;
import java.io.IOException;
import java.net.URI;
import java.net.http.HttpClient;
import java.net.http.HttpRequest;
import java.net.http.HttpResponse;
import java.nio.charset.StandardCharsets;
import java.time.Duration;
import java.time.Instant;
import java.util.Base64;
import java.util.Optional;
import java.util.concurrent.ExecutionException;
import java.util.concurrent.Future;
import java.util.concurrent.TimeUnit;
import java.util.concurrent.TimeoutException;
import java.util.concurrent.atomic.AtomicReference;

/**
 * The reads Foundry sends to Microcks: {@code GET} requests only, as the
 * read-only service account. With a token endpoint, it takes a token with the
 * client-credentials grant and keeps it until shortly before it expires. Each
 * exchange, body included, is bounded by the timeout; no lock is held while
 * waiting, so an unreachable Microcks or Keycloak never queues the requests
 * behind one another. No answer within the timeout, an error status or a
 * refused token is {@link MicrocksUnavailable}.
 */
final class MicrocksReads {
   private static final ObjectMapper JSON = new ObjectMapper();
   private static final Duration EXPIRY_MARGIN = Duration.ofSeconds(30);

   private final HttpClient client;
   private final MicrocksAddress microcks;
   private final Duration timeout;
   private final MicrocksServiceAccount serviceAccount;
   private final AtomicReference<Token> token = new AtomicReference<>(Token.EXPIRED);

   MicrocksReads(URI microcks, Duration timeout, MicrocksServiceAccount serviceAccount) {
      this.client = HttpClient.newBuilder().connectTimeout(timeout).build();
      this.microcks = new MicrocksAddress(microcks);
      this.timeout = timeout;
      this.serviceAccount = serviceAccount;
   }

   /** The JSON answer of a {@code GET} on this Microcks path. */
   JsonNode get(String path) {
      HttpRequest.Builder request = HttpRequest.newBuilder(microcks.of(path)).timeout(timeout).GET().header("Accept",
            "application/json");
      bearer().ifPresent(bearer -> request.header("Authorization", "Bearer " + bearer));
      return send(request.build());
   }

   private Optional<String> bearer() {
      return serviceAccount.tokenEndpoint().map(this::validToken);
   }

   private String validToken(URI endpoint) {
      Token current = token.get();
      if (current.validAt(Instant.now())) {
         return current.value();
      }
      Token renewed = requestToken(endpoint);
      token.set(renewed);
      return renewed.value();
   }

   private Token requestToken(URI endpoint) {
      String credentials = Base64.getEncoder().encodeToString(
            (serviceAccount.clientId() + ":" + serviceAccount.clientSecret()).getBytes(StandardCharsets.UTF_8));
      JsonNode answer = send(HttpRequest.newBuilder(endpoint).timeout(timeout)
            .header("Authorization", "Basic " + credentials).header("Content-Type", "application/x-www-form-urlencoded")
            .POST(HttpRequest.BodyPublishers.ofString("grant_type=client_credentials")).build());
      Duration lifetime = Duration.ofSeconds(answer.path("expires_in").asLong(60));
      Duration margin = lifetime.dividedBy(2).compareTo(EXPIRY_MARGIN) < 0 ? lifetime.dividedBy(2) : EXPIRY_MARGIN;
      return new Token(answer.path("access_token").asText(), Instant.now().plus(lifetime).minus(margin));
   }

   private JsonNode send(HttpRequest request) {
      Future<HttpResponse<String>> exchange = client.sendAsync(request, HttpResponse.BodyHandlers.ofString());
      try {
         HttpResponse<String> response = exchange.get(timeout.toMillis(), TimeUnit.MILLISECONDS);
         if (response.statusCode() < 200 || response.statusCode() >= 300) {
            throw new MicrocksUnavailable();
         }
         return JSON.readTree(response.body());
      } catch (TimeoutException | ExecutionException | IOException unreachable) {
         exchange.cancel(true);
         throw new MicrocksUnavailable(unreachable);
      } catch (InterruptedException interrupted) {
         exchange.cancel(true);
         Thread.currentThread().interrupt();
         throw new MicrocksUnavailable(interrupted);
      }
   }

   /** A bearer token and the instant from which it must be renewed. */
   private record Token(String value, Instant renewAt) {
      static final Token EXPIRED = new Token("", Instant.MIN);

      boolean validAt(Instant now) {
         return now.isBefore(renewAt);
      }
   }
}
