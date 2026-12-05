package io.github.qa.foundry.infrastructure.github;

import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import com.fasterxml.jackson.databind.node.MissingNode;
import java.io.IOException;
import java.net.URI;
import java.net.http.HttpClient;
import java.net.http.HttpRequest;
import java.net.http.HttpResponse;
import java.time.Duration;
import java.util.Set;
import java.util.concurrent.ExecutionException;
import java.util.concurrent.Future;
import java.util.concurrent.TimeUnit;
import java.util.concurrent.TimeoutException;

/**
 * The exchanges Foundry has with the GitHub REST API at its configured base URL
 * ({@code https://api.github.com}, or a GitHub Enterprise Server's
 * {@code https://github.example/api/v3}, base path kept). A bearer token only
 * travels over HTTPS; plain HTTP is accepted on the loopback interface only (a
 * simulated GitHub in a test container). Each exchange, body included, is
 * bounded by the timeout and no lock is held while waiting; no answer in time
 * is {@link GitHubUnreachable}. Tokens never appear in a message.
 */
final class GitHubApi {
   static final ObjectMapper JSON = new ObjectMapper();
   private static final Set<String> LOOPBACK = Set.of("localhost", "127.0.0.1", "[::1]", "::1");

   private final HttpClient client;
   private final String base;
   private final Duration timeout;

   GitHubApi(URI api, Duration timeout) {
      if (!secure(api)) {
         throw new IllegalArgumentException(
               "The GitHub API URL must use https, it receives the GitHub App's tokens: " + api);
      }
      this.client = HttpClient.newBuilder().connectTimeout(timeout).build();
      this.base = api.toString().replaceAll("/+$", "");
      this.timeout = timeout;
   }

   GitHubAnswer get(String path, String bearer) {
      return send(request(path, bearer).GET().build());
   }

   GitHubAnswer post(String path, String bearer, JsonNode body) {
      return send(request(path, bearer).header("Content-Type", "application/json")
            .POST(HttpRequest.BodyPublishers.ofString(body.toString())).build());
   }

   GitHubAnswer put(String path, String bearer, JsonNode body) {
      return send(request(path, bearer).header("Content-Type", "application/json")
            .PUT(HttpRequest.BodyPublishers.ofString(body.toString())).build());
   }

   GitHubAnswer delete(String path, String bearer) {
      return send(request(path, bearer).DELETE().build());
   }

   private HttpRequest.Builder request(String path, String bearer) {
      return HttpRequest.newBuilder(URI.create(base + path)).timeout(timeout)
            .header("Accept", "application/vnd.github+json").header("X-GitHub-Api-Version", "2022-11-28")
            .header("Authorization", "Bearer " + bearer);
   }

   private GitHubAnswer send(HttpRequest request) {
      Future<HttpResponse<String>> exchange = client.sendAsync(request, HttpResponse.BodyHandlers.ofString());
      try {
         HttpResponse<String> response = exchange.get(timeout.toMillis(), TimeUnit.MILLISECONDS);
         return new GitHubAnswer(response.statusCode(), body(response.body()));
      } catch (TimeoutException | ExecutionException | IOException unreachable) {
         exchange.cancel(true);
         throw new GitHubUnreachable(unreachable);
      } catch (InterruptedException interrupted) {
         exchange.cancel(true);
         Thread.currentThread().interrupt();
         throw new GitHubUnreachable(interrupted);
      }
   }

   private static JsonNode body(String text) throws IOException {
      return text == null || text.isBlank() ? MissingNode.getInstance() : JSON.readTree(text);
   }

   private static boolean secure(URI api) {
      return "https".equalsIgnoreCase(api.getScheme())
            || "http".equalsIgnoreCase(api.getScheme()) && LOOPBACK.contains(api.getHost());
   }
}
