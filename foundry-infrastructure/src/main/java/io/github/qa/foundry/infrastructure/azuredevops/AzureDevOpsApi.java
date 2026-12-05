package io.github.qa.foundry.infrastructure.azuredevops;

import com.fasterxml.jackson.core.JsonProcessingException;
import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import com.fasterxml.jackson.databind.node.MissingNode;
import java.net.URI;
import java.net.URLEncoder;
import java.net.http.HttpClient;
import java.net.http.HttpRequest;
import java.net.http.HttpResponse;
import java.nio.charset.StandardCharsets;
import java.time.Duration;
import java.util.Set;
import java.util.concurrent.ExecutionException;
import java.util.concurrent.Future;
import java.util.concurrent.TimeUnit;
import java.util.concurrent.TimeoutException;

/**
 * The exchanges Foundry has with the Azure DevOps REST API (version 7.1) at its
 * configured base URL ({@code https://dev.azure.com}, or an Azure DevOps
 * Server's {@code https://server/tfs}, base path kept), each with Foundry's
 * token. The token only travels over HTTPS; plain HTTP is accepted on the
 * loopback interface only (a simulated Azure DevOps in a test container). Each
 * exchange, body included, is bounded by the timeout and no lock is held while
 * waiting; no answer in time is {@link AzureDevOpsUnreachable}. Each exchange
 * asks Azure DevOps not to redirect a refused token to its sign-in page
 * ({@code X-TFS-FedAuthRedirect: Suppress}); a body that is not JSON is read as
 * none. The token never appears in a message.
 */
final class AzureDevOpsApi {
   static final ObjectMapper JSON = new ObjectMapper();
   private static final Set<String> LOOPBACK = Set.of("localhost", "127.0.0.1", "[::1]", "::1");
   private static final String VERSION = "api-version=7.1";

   private final HttpClient client;
   private final String base;
   private final Duration timeout;
   private final AzureDevOpsToken token;

   AzureDevOpsApi(URI api, Duration timeout, AzureDevOpsToken token) {
      if (!secure(api)) {
         throw new IllegalArgumentException("The Azure DevOps URL must use https, it receives Foundry's token: " + api);
      }
      this.client = HttpClient.newBuilder().connectTimeout(timeout).build();
      this.base = api.toString().replaceAll("/+$", "");
      this.timeout = timeout;
      this.token = token;
   }

   /** A query parameter's value, encoded. */
   static String encoded(String value) {
      return URLEncoder.encode(value, StandardCharsets.UTF_8);
   }

   AzureDevOpsAnswer get(String path) {
      return send(request(path).GET().build());
   }

   AzureDevOpsAnswer post(String path, JsonNode body) {
      return send(request(path).header("Content-Type", "application/json")
            .POST(HttpRequest.BodyPublishers.ofString(body.toString())).build());
   }

   AzureDevOpsAnswer patch(String path, JsonNode body) {
      return send(request(path).header("Content-Type", "application/json")
            .method("PATCH", HttpRequest.BodyPublishers.ofString(body.toString())).build());
   }

   private HttpRequest.Builder request(String path) {
      String separator = path.contains("?") ? "&" : "?";
      return HttpRequest.newBuilder(URI.create(base + path + separator + VERSION)).timeout(timeout)
            .header("Accept", "application/json").header("Authorization", token.authorization())
            .header("X-TFS-FedAuthRedirect", "Suppress");
   }

   private AzureDevOpsAnswer send(HttpRequest request) {
      Future<HttpResponse<String>> exchange = client.sendAsync(request, HttpResponse.BodyHandlers.ofString());
      try {
         HttpResponse<String> response = exchange.get(timeout.toMillis(), TimeUnit.MILLISECONDS);
         return new AzureDevOpsAnswer(response.statusCode(), body(response.body()));
      } catch (TimeoutException | ExecutionException unreachable) {
         exchange.cancel(true);
         throw new AzureDevOpsUnreachable(unreachable);
      } catch (InterruptedException interrupted) {
         exchange.cancel(true);
         Thread.currentThread().interrupt();
         throw new AzureDevOpsUnreachable(interrupted);
      }
   }

   /** The JSON body; none when there is no body or it is not JSON (a page). */
   private static JsonNode body(String text) {
      try {
         return text == null || text.isBlank() ? MissingNode.getInstance() : JSON.readTree(text);
      } catch (JsonProcessingException notJson) {
         return MissingNode.getInstance();
      }
   }

   private static boolean secure(URI api) {
      return "https".equalsIgnoreCase(api.getScheme())
            || "http".equalsIgnoreCase(api.getScheme()) && LOOPBACK.contains(api.getHost());
   }
}
