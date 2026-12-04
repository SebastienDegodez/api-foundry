package io.github.qa.foundry.infrastructure.ai;

import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.node.ObjectNode;
import io.github.qa.foundry.application.design.port.AiAnswer;
import io.github.qa.foundry.application.design.port.AiEngine;
import io.github.qa.foundry.application.design.port.AiQuestion;
import io.github.qa.foundry.application.design.port.EnabledEngine;
import io.github.qa.foundry.application.design.port.EngineConnection;
import io.github.qa.foundry.domain.shared.AiProvider;
import io.github.qa.foundry.domain.shared.EnabledSpaces;
import java.io.IOException;
import java.net.URI;
import java.net.http.HttpClient;
import java.net.http.HttpRequest;
import java.net.http.HttpResponse;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.time.Duration;
import java.util.List;
import java.util.Optional;
import java.util.Set;
import java.util.concurrent.CompletableFuture;
import java.util.concurrent.ExecutionException;
import java.util.concurrent.Semaphore;
import java.util.concurrent.TimeUnit;
import java.util.concurrent.TimeoutException;
import java.util.logging.Logger;
import java.util.regex.Pattern;

/**
 * An OpenAI-compatible endpoint as an AI engine of the instance (E4.5),
 * provider {@code openai}: enabled by the instance's settings only, its base
 * URL ({@code https://api.openai.com/v1}, or a local model's), its model and
 * the file of its key (a Kubernetes Secret, read again at each call so that a
 * rotated key is taken). No team setting reaches it: a team space names the
 * provider, never where it is, so no team can send Foundry elsewhere.
 *
 * <p>
 * Each question is one {@code POST <url>/chat/completions} with the JDK HTTP
 * client, following no redirect: the prompt of every engine ({@link AiPrompt}:
 * the gaps' operation, path, name and schema, never a value) as one user
 * message, temperature 0. The key travels only over HTTPS (plain HTTP on the
 * loopback interface only, for a simulated endpoint); a URL with user
 * information, a query or a fragment, a model that is not a model name or a key
 * file that cannot be read stops the start. At most {@code concurrentCalls} run
 * at once, a question beyond them answered nothing; each call, its body
 * included, is bounded by the timeout and its body by {@value #LONGEST_ANSWER}
 * bytes. An error status, a timeout, a body too long or not JSON, or a message
 * without one JSON object answers nothing: never an error. The model version is
 * the answer's {@code model} when it is a model name, the configured one
 * otherwise. Neither the key, the prompt nor the answer is logged.
 */
public final class OpenAiCompatibleEngine implements AiEngine {
   static final AiProvider PROVIDER = new AiProvider("openai");
   static final int LONGEST_ANSWER = 64 * 1024;
   static final int LONGEST_KEY = 4 * 1024;
   private static final Pattern MODEL = Pattern.compile("[A-Za-z0-9][A-Za-z0-9._:/-]{0,63}");
   private static final Set<String> LOOPBACK = Set.of("localhost", "127.0.0.1", "[::1]", "::1");
   private static final Logger LOG = Logger.getLogger(OpenAiCompatibleEngine.class.getName());

   private final EnabledEngine engine;
   private final Endpoint endpoint;
   private final HttpClient client;
   private final Semaphore calls;

   /**
    * The engine of this endpoint and model, with its key file if any, serving
    * these team spaces; refused when the settings are not usable.
    */
   public OpenAiCompatibleEngine(URI url, String model, Optional<Path> keyFile, EnabledSpaces spaces, Duration timeout,
         int concurrentCalls) {
      URI checked = checked(url, keyFile.isPresent());
      if (model == null || !MODEL.matcher(model).matches()) {
         throw new IllegalArgumentException("foundry.ai.openai.model must name a model: " + model);
      }
      keyFile.ifPresent(OpenAiCompatibleEngine::readable);
      this.engine = new EnabledEngine(PROVIDER, model, spaces,
            new EngineConnection(checked.toString(), keyFile.map(Path::toString).orElse("")));
      this.endpoint = new Endpoint(URI.create(checked.toString().replaceAll("/+$", "") + "/chat/completions"), keyFile,
            timeout);
      this.client = HttpClient.newBuilder().connectTimeout(timeout).followRedirects(HttpClient.Redirect.NEVER).build();
      this.calls = new Semaphore(Math.max(1, concurrentCalls));
   }

   @Override
   public List<EnabledEngine> enabled() {
      return List.of(engine);
   }

   @Override
   public Optional<AiAnswer> fill(AiQuestion question) {
      if (!PROVIDER.equals(question.provider())) {
         return Optional.empty();
      }
      if (!calls.tryAcquire()) {
         LOG.warning("The OpenAI-compatible endpoint is already called as many times as allowed: "
               + "the gaps of this generation stay without AI value");
         return Optional.empty();
      }
      try {
         return request(question).flatMap(this::answer).flatMap(response -> answer(response, question));
      } finally {
         calls.release();
      }
   }

   private Optional<HttpRequest> request(AiQuestion question) {
      ObjectNode body = AiAnswerText.JSON.createObjectNode().put("model", engine.model()).put("temperature", 0);
      body.putArray("messages").addObject().put("role", "user").put("content", AiPrompt.of(question));
      HttpRequest.Builder request = HttpRequest.newBuilder(endpoint.completions()).timeout(endpoint.timeout())
            .header("Content-Type", "application/json").header("Accept", "application/json")
            .POST(HttpRequest.BodyPublishers.ofString(body.toString(), StandardCharsets.UTF_8));
      if (endpoint.keyFile().isEmpty()) {
         return Optional.of(request.build());
      }
      return key(endpoint.keyFile().get()).map(key -> request.header("Authorization", "Bearer " + key).build());
   }

   /** The body of a 200, read within the timeout and its bound. */
   private Optional<byte[]> answer(HttpRequest request) {
      CompletableFuture<HttpResponse<Optional<byte[]>>> exchange = client.sendAsync(request,
            BoundedBody.handler(LONGEST_ANSWER));
      try {
         HttpResponse<Optional<byte[]>> response = exchange.get(endpoint.timeout().toMillis(), TimeUnit.MILLISECONDS);
         if (response.statusCode() != 200 || response.body().isEmpty()) {
            return failed("answered " + response.statusCode() + " or too long a body");
         }
         return response.body();
      } catch (TimeoutException late) {
         exchange.cancel(true);
         return failed("did not answer in time");
      } catch (ExecutionException unreachable) {
         return failed("could not be reached");
      } catch (InterruptedException interrupted) {
         exchange.cancel(true);
         Thread.currentThread().interrupt();
         return failed("was interrupted");
      }
   }

   /**
    * The values of the first JSON object of the first choice's message, and the
    * model version that answered.
    */
   private Optional<AiAnswer> answer(byte[] body, AiQuestion question) {
      Optional<JsonNode> response = AiAnswerText.jsonObject(new String(body, StandardCharsets.UTF_8));
      Optional<AiAnswer> answer = response.map(json -> json.path("choices").path(0).path("message").path("content"))
            .filter(JsonNode::isTextual).flatMap(content -> AiAnswerText.jsonObject(content.textValue()))
            .map(values -> new AiAnswer(model(response.get()), AiAnswerText.values(values, question.fields().size()),
                  AiAnswerText.skills(values, question.fields().size())));
      if (answer.isEmpty()) {
         LOG.warning("The OpenAI-compatible endpoint answered no JSON object: "
               + "the gaps of this generation stay without AI value");
      }
      return answer;
   }

   private String model(JsonNode response) {
      return Optional.of(response.path("model")).filter(JsonNode::isTextual).map(JsonNode::textValue)
            .filter(named -> MODEL.matcher(named).matches()).orElse(engine.model());
   }

   private static <T> Optional<T> failed(String reason) {
      LOG.warning(
            () -> "The OpenAI-compatible endpoint " + reason + ": the gaps of this generation stay without AI value");
      return Optional.empty();
   }

   /** The key of the file, read now; none when it cannot be read. */
   private static Optional<String> key(Path file) {
      try {
         if (Files.size(file) > LONGEST_KEY) {
            return failed("key file is too long");
         }
         return Optional.of(Files.readString(file, StandardCharsets.UTF_8).strip()).filter(key -> !key.isEmpty())
               .filter(key -> key.chars().allMatch(character -> character > ' ' && character < 127));
      } catch (IOException | RuntimeException unreadable) {
         return failed("key file cannot be read");
      }
   }

   private static void readable(Path file) {
      if (key(file).isEmpty()) {
         throw new IllegalArgumentException("foundry.ai.openai.key-path names no readable key: " + file);
      }
   }

   /**
    * The base URL, an absolute http or https URL without user information, query
    * nor fragment; plain HTTP with a key only on the loopback interface.
    */
   private static URI checked(URI url, boolean keyed) {
      if (url == null || url.getHost() == null || url.getRawUserInfo() != null || url.getRawQuery() != null
            || url.getRawFragment() != null) {
         throw new IllegalArgumentException(
               "foundry.ai.openai.url must be an http or https URL without user, query nor fragment");
      }
      boolean https = "https".equalsIgnoreCase(url.getScheme());
      boolean http = "http".equalsIgnoreCase(url.getScheme());
      if (!https && !(http && (!keyed || LOOPBACK.contains(url.getHost())))) {
         throw new IllegalArgumentException("foundry.ai.openai.url must use https, it receives the key: " + url);
      }
      return url;
   }

   /** Where the chat completions are asked, with what key and for how long. */
   private record Endpoint(URI completions, Optional<Path> keyFile, Duration timeout) {
   }
}
