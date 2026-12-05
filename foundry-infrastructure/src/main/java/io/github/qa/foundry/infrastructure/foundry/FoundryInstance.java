package io.github.qa.foundry.infrastructure.foundry;

import com.fasterxml.jackson.core.JsonProcessingException;
import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import com.fasterxml.jackson.databind.node.MissingNode;
import java.io.ByteArrayOutputStream;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.net.URI;
import java.net.URLEncoder;
import java.net.http.HttpClient;
import java.net.http.HttpRequest;
import java.net.http.HttpResponse;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.time.Duration;
import java.util.HashMap;
import java.util.LinkedHashMap;
import java.util.Map;
import java.util.Optional;
import java.util.Set;
import java.util.UUID;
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

   /**
    * Opens the pull request of the proposal onto this base branch of this
    * repository, on its forge (E1.5); answers its address and its branch.
    */
   public JsonNode openPullRequest(String proposalId, String forge, String repository, String base) {
      Map<String, String> target = new HashMap<>();
      target.put("forge", forge);
      target.put("repository", repository);
      target.put("base", base);
      return json(send(posted(proposal(proposalId, "/pull-request"), target), HttpResponse.BodyHandlers.ofString()));
   }

   /** Imports a HAR file into the traffic of the team space (E2.17). */
   public JsonNode importHar(Path har) {
      HttpRequest.Builder request = request("/api/traffic/har").header("Content-Type", "application/json")
            .POST(HttpRequest.BodyPublishers.ofByteArray(read(har)));
      return json(send(request, HttpResponse.BodyHandlers.ofString()));
   }

   /**
    * The field-level divergences between the contracts of the team space and their
    * traffic (E2.9, E2.11).
    */
   public JsonNode divergences() {
      return json(send(request("/api/traffic/divergences").GET(), HttpResponse.BodyHandlers.ofString()));
   }

   /**
    * The Arazzo workflows the traffic of the team space gives for this contract,
    * previewed with their checks (E3.1); the default correlation header when none
    * is named.
    */
   public JsonNode trafficWorkflows(Path contract, String header) {
      return json(send(multipart("/api/workflows/traffic", workflowParts(contract, header)),
            HttpResponse.BodyHandlers.ofString()));
   }

   /** The file of one previewed workflow, rebuilt from the same inputs (E3.1). */
   public String trafficWorkflowFile(Path contract, String header, String workflow, String previewed) {
      Map<String, Part> parts = new LinkedHashMap<>(workflowParts(contract, header));
      parts.put("workflow", Part.text(workflow));
      parts.put("previewed", Part.text(previewed));
      HttpRequest.Builder request = multipart("/api/workflows/traffic/file", parts).setHeader("Accept",
            "application/yaml, application/json");
      return send(request, HttpResponse.BodyHandlers.ofString()).body();
   }

   /**
    * The examples of the steps of an existing Arazzo document (E3.8), with the
    * proposal of the new ones when one is submitted.
    */
   public JsonNode arazzoExamples(Path contract, Path arazzo) {
      Map<String, Part> parts = new LinkedHashMap<>();
      parts.put("contract", Part.file(contract, read(contract)));
      parts.put("arazzo", Part.file(arazzo, read(arazzo)));
      return json(send(multipart("/api/workflows/arazzo-examples", parts), HttpResponse.BodyHandlers.ofString()));
   }

   /** The corrected version of an audited contract, previewed (E1.9, E1.15). */
   public JsonNode correction(String contract) {
      return json(send(request("/api/audits/correction?contract=" + encoded(contract)).GET(),
            HttpResponse.BodyHandlers.ofString()));
   }

   /**
    * Opens the pull request of the corrected contract, holding the patch whose
    * preview had this digest (E1.15).
    */
   public JsonNode openCorrection(String contract, String digest) {
      return json(send(
            request("/api/audits/correction/pull-request?contract=" + encoded(contract) + "&digest=" + encoded(digest))
                  .POST(HttpRequest.BodyPublishers.noBody()),
            HttpResponse.BodyHandlers.ofString()));
   }

   private static Map<String, Part> workflowParts(Path contract, String header) {
      Map<String, Part> parts = new LinkedHashMap<>();
      parts.put("contract", Part.file(contract, read(contract)));
      parts.put("header", Part.text(header == null ? "" : header));
      parts.put("traceFallback", Part.text("true"));
      return parts;
   }

   private HttpRequest.Builder multipart(String path, Map<String, Part> parts) {
      String boundary = "foundry-" + UUID.randomUUID();
      ByteArrayOutputStream body = new ByteArrayOutputStream();
      parts.forEach((name, part) -> part.writeTo(body, boundary, name));
      body.writeBytes(("--" + boundary + "--\r\n").getBytes(StandardCharsets.UTF_8));
      return request(path).header("Content-Type", "multipart/form-data; boundary=" + boundary)
            .POST(HttpRequest.BodyPublishers.ofByteArray(body.toByteArray()));
   }

   private static byte[] read(Path file) {
      try {
         return Files.readAllBytes(file);
      } catch (IOException unreadable) {
         throw new UncheckedIOException(file.toString(), unreadable);
      }
   }

   private static String encoded(String value) {
      return URLEncoder.encode(String.valueOf(value), StandardCharsets.UTF_8).replace("+", "%20");
   }

   /** One part of a multipart body: a field's text, or a file with its name. */
   private record Part(String filename, byte[] content) {
      static Part text(String value) {
         return new Part(null, value.getBytes(StandardCharsets.UTF_8));
      }

      static Part file(Path file, byte[] content) {
         return new Part(String.valueOf(file.getFileName()), content);
      }

      void writeTo(ByteArrayOutputStream body, String boundary, String name) {
         StringBuilder head = new StringBuilder("--").append(boundary).append("\r\n")
               .append("Content-Disposition: form-data; name=\"").append(name).append('"');
         if (filename != null) {
            head.append("; filename=\"").append(filename.replaceAll("[\"\r\n]", "")).append("\"\r\n")
                  .append("Content-Type: application/octet-stream");
         }
         head.append("\r\n\r\n");
         body.writeBytes(head.toString().getBytes(StandardCharsets.UTF_8));
         body.writeBytes(content);
         body.writeBytes("\r\n".getBytes(StandardCharsets.UTF_8));
      }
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
