package io.github.qa.foundry.infrastructure.har;

import com.fasterxml.jackson.core.JacksonException;
import com.fasterxml.jackson.core.JsonFactory;
import com.fasterxml.jackson.core.JsonParser;
import com.fasterxml.jackson.core.JsonToken;
import com.fasterxml.jackson.core.StreamReadConstraints;
import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import io.github.qa.foundry.application.traffic.port.RecordingNotReadable;
import io.github.qa.foundry.application.traffic.port.RecordingReader;
import io.github.qa.foundry.application.traffic.port.RecordingTooLarge;
import io.github.qa.foundry.domain.traffic.Exchange;
import io.github.qa.foundry.domain.traffic.ExchangeRequest;
import io.github.qa.foundry.domain.traffic.ExchangeResponse;
import io.github.qa.foundry.domain.traffic.Headers;
import io.github.qa.foundry.domain.traffic.HostName;
import io.github.qa.foundry.domain.traffic.HttpMessage;
import io.github.qa.foundry.domain.traffic.HttpMethod;
import io.github.qa.foundry.domain.traffic.IgnoredEntries;
import io.github.qa.foundry.domain.traffic.MessageBody;
import io.github.qa.foundry.domain.traffic.RecordedCall;
import io.github.qa.foundry.domain.traffic.Recording;
import io.github.qa.foundry.domain.traffic.RequestLine;
import io.github.qa.foundry.domain.traffic.RequestTarget;
import io.github.qa.foundry.domain.traffic.StatusCode;
import java.io.IOException;
import java.io.InputStream;
import java.net.URI;
import java.net.URISyntaxException;
import java.nio.ByteBuffer;
import java.nio.charset.CharacterCodingException;
import java.nio.charset.CodingErrorAction;
import java.nio.charset.StandardCharsets;
import java.util.ArrayList;
import java.util.Base64;
import java.util.List;
import java.util.Locale;
import java.util.Optional;
import java.util.Set;
import java.util.TreeMap;

/**
 * Reads a HAR 1.2 file as browsers export it (E2.17). Anti-Corruption Layer:
 * each entry of {@code log.entries} a {@link RecordedCall}, the host of its URL
 * and an {@link Exchange} of the same model as an OTLP span gives: method, the
 * path and query of its URL as recorded, status, headers (names lower-cased, a
 * repeated header joined by {@code ", "}, HTTP/2 pseudo-headers left out), the
 * request's {@code postData.text} and the response's {@code content.text},
 * decoded first when its {@code encoding} is {@code base64}. An entry that is
 * no HTTP call (no absolute {@code http} or {@code https} URL, a status outside
 * 100–599, as a request the browser cancelled) is ignored and counted. A body
 * longer than its bound, or not UTF-8 once decoded, is left out, a base64 body
 * before it is decoded. Untrusted input (§11 Innocuité): walked token by token
 * with Jackson's streaming parser, nesting at most {@value #MOST_NESTING} deep,
 * each entry read alone, at most the entries given, beyond,
 * {@link RecordingTooLarge}; what is not a HAR, {@link RecordingNotReadable},
 * whose message never quotes the file. The caller bounds the stream.
 */
public final class HarRecordings implements RecordingReader {
   static final int MOST_NESTING = 32;
   private static final Set<String> SCHEMES = Set.of("http", "https");
   private static final String BASE64 = "base64";
   private static final String JOINED = ", ";
   private static final int LOWEST_STATUS = 100;
   private static final int HIGHEST_STATUS = 599;

   private final ObjectMapper json;
   private final int entryLimit;
   private final int bodyLimit;

   /**
    * A reader of at most that many entries, each body at most that many
    * characters, no string longer than the file can be.
    */
   public HarRecordings(int entryLimit, int bodyLimit, int fileLimit) {
      this.json = new ObjectMapper(
            JsonFactory.builder().streamReadConstraints(StreamReadConstraints.builder().maxNestingDepth(MOST_NESTING)
                  .maxNumberLength(400).maxStringLength(Math.max(fileLimit, 1)).build()).build());
      this.entryLimit = entryLimit;
      this.bodyLimit = bodyLimit;
   }

   @Override
   public Recording recording(InputStream file) {
      try (JsonParser parser = json.createParser(file)) {
         Optional<Recording> recording = Optional.empty();
         expect(parser.nextToken(), JsonToken.START_OBJECT);
         while (parser.nextToken() == JsonToken.FIELD_NAME) {
            String field = parser.currentName();
            parser.nextToken();
            if ("log".equals(field)) {
               recording = Optional.of(log(parser));
            } else {
               parser.skipChildren();
            }
         }
         expect(parser.nextToken(), null);
         return recording.orElseThrow(() -> new RecordingNotReadable(null));
      } catch (JacksonException | IllegalArgumentException notAHar) {
         throw new RecordingNotReadable(notAHar);
      } catch (IOException unreadable) {
         throw new RecordingNotReadable(unreadable);
      }
   }

   private Recording log(JsonParser parser) throws IOException {
      expect(parser.currentToken(), JsonToken.START_OBJECT);
      Optional<Recording> recording = Optional.empty();
      while (parser.nextToken() == JsonToken.FIELD_NAME) {
         String field = parser.currentName();
         parser.nextToken();
         if ("entries".equals(field)) {
            recording = Optional.of(entries(parser));
         } else {
            parser.skipChildren();
         }
      }
      return recording.orElseThrow(() -> new RecordingNotReadable(null));
   }

   private Recording entries(JsonParser parser) throws IOException {
      expect(parser.currentToken(), JsonToken.START_ARRAY);
      List<RecordedCall> calls = new ArrayList<>();
      int entries = 0;
      while (parser.nextToken() != JsonToken.END_ARRAY) {
         entries++;
         if (entries > entryLimit) {
            throw new RecordingTooLarge(entryLimit);
         }
         JsonNode entry = json.readTree(parser);
         call(entry).ifPresent(calls::add);
      }
      return new Recording(calls, new IgnoredEntries(entries - calls.size()));
   }

   private Optional<RecordedCall> call(JsonNode entry) {
      JsonNode request = entry.path("request");
      JsonNode response = entry.path("response");
      int status = response.path("status").asInt(0);
      String method = request.path("method").asText("").strip();
      Optional<URI> url = url(request.path("url").asText(""));
      if (method.isEmpty() || status < LOWEST_STATUS || status > HIGHEST_STATUS || url.isEmpty()) {
         return Optional.empty();
      }
      URI target = url.get();
      String path = Optional.ofNullable(target.getRawPath()).filter(raw -> !raw.isEmpty()).orElse("/");
      Exchange exchange = new Exchange(
            new ExchangeRequest(
                  new RequestLine(new HttpMethod(method.toUpperCase(Locale.ROOT)),
                        new RequestTarget(path, Optional.ofNullable(target.getRawQuery()))),
                  new HttpMessage(headers(request.path("headers")), body(request.path("postData")))),
            new ExchangeResponse(new StatusCode(status),
                  new HttpMessage(headers(response.path("headers")), body(response.path("content")))));
      return Optional.of(new RecordedCall(new HostName(target.getHost()), exchange));
   }

   private static Optional<URI> url(String text) {
      try {
         URI url = new URI(text);
         return Optional.of(url).filter(read -> read.getScheme() != null
               && SCHEMES.contains(read.getScheme().toLowerCase(Locale.ROOT)) && read.getHost() != null);
      } catch (URISyntaxException notAUrl) {
         return Optional.empty();
      }
   }

   private static Headers headers(JsonNode headers) {
      TreeMap<String, String> read = new TreeMap<>();
      headers.forEach(header -> {
         String name = header.path("name").asText("").strip().toLowerCase(Locale.ROOT);
         String value = header.path("value").asText("");
         if (!name.isEmpty() && !name.startsWith(":")) {
            read.merge(name, value, (first, second) -> first + JOINED + second);
         }
      });
      return new Headers(read);
   }

   private Optional<MessageBody> body(JsonNode content) {
      JsonNode text = content.path("text");
      if (!text.isTextual() || text.asText().isEmpty()) {
         return Optional.empty();
      }
      boolean encoded = BASE64.equalsIgnoreCase(content.path("encoding").asText(""));
      return (encoded ? decoded(text.asText()) : Optional.of(text.asText()))
            .filter(body -> !body.isEmpty() && body.length() <= bodyLimit).map(MessageBody::new);
   }

   /**
    * The text a base64 body holds when it is UTF-8; none when its decoded length
    * would pass the bound, checked before it is decoded.
    */
   private Optional<String> decoded(String encoded) {
      if (encoded.length() / 4L * 3L > (long) bodyLimit * 4L) {
         return Optional.empty();
      }
      try {
         byte[] bytes = Base64.getMimeDecoder().decode(encoded);
         return Optional.of(StandardCharsets.UTF_8.newDecoder().onMalformedInput(CodingErrorAction.REPORT)
               .onUnmappableCharacter(CodingErrorAction.REPORT).decode(ByteBuffer.wrap(bytes)).toString());
      } catch (IllegalArgumentException | CharacterCodingException notText) {
         return Optional.empty();
      }
   }

   private static void expect(JsonToken token, JsonToken expected) {
      if (token != expected) {
         throw new RecordingNotReadable(null);
      }
   }
}
