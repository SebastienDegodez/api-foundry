package io.github.qa.foundry.infrastructure.foundry;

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
import java.util.HashMap;
import java.util.Map;
import java.util.Optional;
import java.util.Set;
import java.util.concurrent.ExecutionException;
import java.util.concurrent.Future;
import java.util.concurrent.TimeUnit;
import java.util.concurrent.TimeoutException;

/**
 * The HTTP resources of a shared Foundry instance, as {@code foundry review}
 * calls them (E5.4): proposals live in that instance, so the CLI decides on
 * them through the same resources, hence the same commands, as the Review
 * screen. Each exchange carries the person's bearer token, when given, the team
 * space they work in ({@code Foundry-Team-Space}) and their language
 * ({@code Accept-Language}), so that a refusal comes back in it. The token only
 * travels over HTTPS; plain HTTP is accepted on the loopback interface only.
 * Each exchange is bounded by the timeout; no answer in time is
 * {@link FoundryUnreachable}, an answer outside 2xx is {@link FoundryRefused}.
 * The token never appears in a message.
 */
public final class FoundryInstance {
   private static final ObjectMapper JSON = new ObjectMapper();
   private static final Set<String> LOOPBACK = Set.of("localhost", "127.0.0.1", "[::1]", "::1");
   private static final Duration TIMEOUT = Duration.ofSeconds(30);

   private final HttpClient client;
   private final String base;
   private final Map<String, String> headers;

   /**
    * The instance at this address ({@code https://foundry.example.com/}, base path
    * kept), with these headers on every exchange.
    */
   private FoundryInstance(URI address, Map<String, String> headers) {
      this.client = HttpClient.newBuilder().connectTimeout(TIMEOUT).build();
      this.base = address.toString().replaceAll("/+$", "");
      this.headers = Map.copyOf(headers);
   }

   /**
    * The instance at this address, called as the person holding this token, in
    * this team space and language; a token over plain HTTP outside the loopback
    * interface is refused before anything is sent.
    */
   public static FoundryInstance at(URI address, Optional<String> token, Optional<String> teamSpace, String language) {
      if (token.isPresent() && !secure(address)) {
         throw new IllegalArgumentException("The Foundry URL must use https, it receives your token: " + address);
      }
      Map<String, String> headers = new HashMap<>();
      headers.put("Accept-Language", language);
      token.ifPresent(bearer -> headers.put("Authorization", "Bearer " + bearer));
      teamSpace.ifPresent(space -> headers.put("Foundry-Team-Space", space));
      return new FoundryInstance(address, headers);
   }

   /** The proposal, as the Review screen reads it. */
   public JsonNode proposal(String proposalId) {
      return json(send(request(proposal(proposalId, "")).GET(), HttpResponse.BodyHandlers.ofString()));
   }

   /**
    * Takes a decision on an item: {@code accept}, {@code reject} or
    * {@code correct}, with its JSON body; answers the proposal after it.
    */
   public JsonNode decide(String proposalId, String decision, Map<String, String> body) {
      return json(send(posted(proposal(proposalId, "/items/" + decision), body), HttpResponse.BodyHandlers.ofString()));
   }

   /** Approves the proposal; answers it once approved. */
   public JsonNode approve(String proposalId) {
      return json(send(request(proposal(proposalId, "/approval")).POST(HttpRequest.BodyPublishers.noBody()),
            HttpResponse.BodyHandlers.ofString()));
   }

   /** The ZIP archive of an approved proposal. */
   public byte[] archive(String proposalId) {
      HttpRequest.Builder request = request(proposal(proposalId, "/archive"))
            .setHeader("Accept", "application/zip, application/json").GET();
      HttpResponse<byte[]> response = send(request, HttpResponse.BodyHandlers.ofByteArray());
      return response.body();
   }

   /** The delivery preview: files, their diff and the changes. */
   public JsonNode preview(String proposalId) {
      return json(send(request(proposal(proposalId, "/preview")).GET(), HttpResponse.BodyHandlers.ofString()));
   }

   /** The verdict of the checks of E1.10 on the proposal. */
   public JsonNode checks(String proposalId) {
      return json(send(request(proposal(proposalId, "/checks")).GET(), HttpResponse.BodyHandlers.ofString()));
   }

   /**
    * Whether the team allows the automatic merge of its pull requests, and where
    * the one of this proposal stands (E4.3).
    */
   public JsonNode automaticMerge(String proposalId) {
      return json(send(request(proposal(proposalId, "/automatic-merge")).GET(), HttpResponse.BodyHandlers.ofString()));
   }

   /** The pull request description of the proposal. */
   public JsonNode description(String proposalId) {
      return json(send(request(proposal(proposalId, "/pull-request-description")).GET(),
            HttpResponse.BodyHandlers.ofString()));
   }

   /** Replaces the pull request description; answers it once saved. */
   public JsonNode describe(String proposalId, String title, String body) {
      String text = JSON.createObjectNode().put("title", title).put("body", body).toString();
      HttpRequest.Builder request = request(proposal(proposalId, "/pull-request-description"))
            .header("Content-Type", "application/json").PUT(HttpRequest.BodyPublishers.ofString(text));
      return json(send(request, HttpResponse.BodyHandlers.ofString()));
   }

   private String proposal(String proposalId, String suffix) {
      return "/api/proposals/" + URLEncoder.encode(proposalId, StandardCharsets.UTF_8).replace("+", "%20") + suffix;
   }

   private HttpRequest.Builder posted(String path, Map<String, String> body) {
      String text = JSON.valueToTree(body).toString();
      return request(path).header("Content-Type", "application/json").POST(HttpRequest.BodyPublishers.ofString(text));
   }

   private HttpRequest.Builder request(String path) {
      HttpRequest.Builder request = HttpRequest.newBuilder(URI.create(base + path)).timeout(TIMEOUT).header("Accept",
            "application/json");
      headers.forEach(request::header);
      return request;
   }

   private <T> HttpResponse<T> send(HttpRequest.Builder request, HttpResponse.BodyHandler<T> handler) {
      Future<HttpResponse<T>> exchange = client.sendAsync(request.build(), handler);
      try {
         return refusedOrAnswered(exchange.get(TIMEOUT.toMillis(), TimeUnit.MILLISECONDS));
      } catch (TimeoutException | ExecutionException unreachable) {
         exchange.cancel(true);
         throw new FoundryUnreachable(base, unreachable);
      } catch (InterruptedException interrupted) {
         exchange.cancel(true);
         Thread.currentThread().interrupt();
         throw new FoundryUnreachable(base, interrupted);
      }
   }

   private static <T> HttpResponse<T> refusedOrAnswered(HttpResponse<T> response) {
      if (response.statusCode() < 200 || response.statusCode() >= 300) {
         JsonNode refusal = body(text(response.body()));
         throw new FoundryRefused(response.statusCode(), refusal.path("reason").asText(""),
               refusal.path("message").asText(""));
      }
      return response;
   }

   /** The text of a body read as text or as bytes (a refused archive). */
   private static String text(Object body) {
      return body instanceof byte[] bytes ? new String(bytes, StandardCharsets.UTF_8) : String.valueOf(body);
   }

   private static JsonNode json(HttpResponse<String> response) {
      return body(response.body());
   }

   /** The JSON body; none when there is no body or it is not JSON (a page). */
   private static JsonNode body(String text) {
      try {
         return text == null || text.isBlank() ? MissingNode.getInstance() : JSON.readTree(text);
      } catch (JsonProcessingException notJson) {
         return MissingNode.getInstance();
      }
   }

   private static boolean secure(URI address) {
      return "https".equalsIgnoreCase(address.getScheme())
            || "http".equalsIgnoreCase(address.getScheme()) && LOOPBACK.contains(address.getHost());
   }
}
