package io.github.qa.foundry.infrastructure.har;

import com.fasterxml.jackson.core.JacksonException;
import com.fasterxml.jackson.core.JsonFactory;
import com.fasterxml.jackson.core.JsonParser;
import com.fasterxml.jackson.core.JsonToken;
import com.fasterxml.jackson.core.StreamReadConstraints;
import com.fasterxml.jackson.core.exc.StreamConstraintsException;
import io.github.qa.foundry.application.traffic.port.RecordingFieldRepeated;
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
import java.util.HashMap;
import java.util.HashSet;
import java.util.List;
import java.util.Locale;
import java.util.Map;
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
 * a value at most {@value #MOST_VALUE_CHARACTERS} characters, at most
 * {@value #MOST_TOKENS} tokens: of each entry only the fields an exchange needs
 * are read, every other value skipped unread, at most {@value #MOST_HEADERS}
 * headers a message (the others skipped), so that no entry is ever held as a
 * tree. A field it reads, met twice in one object (two {@code headers} of one
 * request), is {@link RecordingFieldRepeated}; the headers of a message hold at
 * most {@value #MOST_VALUE_CHARACTERS} characters, beyond,
 * {@link RecordingTooLarge}. At most the entries given, beyond,
 * {@link RecordingTooLarge}; what is not a HAR, {@link RecordingNotReadable},
 * whose message never quotes the file. The caller bounds the stream.
 */
public final class HarRecordings implements RecordingReader {
   static final int MOST_NESTING = 32;
   static final int MOST_VALUE_CHARACTERS = 4 * 1024 * 1024;
   static final long MOST_TOKENS = 8_000_000L;
   static final int MOST_HEADERS = 512;
   private static final Set<String> SCHEMES = Set.of("http", "https");
   private static final String BASE64 = "base64";
   private static final String JOINED = ", ";
   private static final int LOWEST_STATUS = 100;
   private static final int HIGHEST_STATUS = 599;
   private static final JsonFactory JSON = JsonFactory.builder()
         .streamReadConstraints(StreamReadConstraints.builder().maxNestingDepth(MOST_NESTING).maxNumberLength(400)
               .maxStringLength(MOST_VALUE_CHARACTERS).maxTokenCount(MOST_TOKENS).build())
         .build();

   private final int entryLimit;
   private final int bodyLimit;

   /**
    * A reader of at most that many entries, each body at most that many
    * characters.
    */
   public HarRecordings(int entryLimit, int bodyLimit) {
      this.entryLimit = entryLimit;
      this.bodyLimit = bodyLimit;
   }

   @Override
   public Recording recording(InputStream file) {
      try (JsonParser parser = JSON.createParser(file)) {
         expect(parser.nextToken(), JsonToken.START_OBJECT);
         Optional<Recording> recording = Optional.empty();
         Set<String> read = new HashSet<>();
         while (parser.nextToken() == JsonToken.FIELD_NAME) {
            String field = parser.currentName();
            parser.nextToken();
            if ("log".equals(field)) {
               once(read, field);
               recording = Optional.of(log(parser));
            } else {
               parser.skipChildren();
            }
         }
         expect(parser.nextToken(), null);
         return recording.orElseThrow(() -> new RecordingNotReadable(null));
      } catch (StreamConstraintsException pastABound) {
         throw tooLargeOrNotReadable(pastABound);
      } catch (JacksonException | IllegalArgumentException notAHar) {
         throw new RecordingNotReadable(notAHar);
      } catch (IOException unreadable) {
         throw new RecordingNotReadable(unreadable);
      }
   }

   private Recording log(JsonParser parser) throws IOException {
      expect(parser.currentToken(), JsonToken.START_OBJECT);
      Optional<Recording> recording = Optional.empty();
      Set<String> read = new HashSet<>();
      while (parser.nextToken() == JsonToken.FIELD_NAME) {
         String name = parser.currentName();
         parser.nextToken();
         if ("entries".equals(name)) {
            once(read, name);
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
            throw new RecordingTooLarge(RecordingTooLarge.Bound.ENTRIES, entryLimit);
         }
         entry(parser).call().ifPresent(calls::add);
      }
      return new Recording(calls, new IgnoredEntries(entries - calls.size()));
   }

   /** The fields of one entry an exchange needs, every other value skipped. */
   private Entry entry(JsonParser parser) throws IOException {
      Entry entry = new Entry();
      if (parser.currentToken() != JsonToken.START_OBJECT) {
         parser.skipChildren();
         return entry;
      }
      Set<String> read = new HashSet<>();
      while (parser.nextToken() == JsonToken.FIELD_NAME) {
         String field = parser.currentName();
         parser.nextToken();
         switch (field) {
            case "request" -> message(parser, entry.request, Set.of("method", "url"), "postData", once(read, field));
            case "response" -> message(parser, entry.response, Set.of("status"), "content", once(read, field));
            default -> parser.skipChildren();
         }
      }
      return entry;
   }

   /**
    * Reads a request or a response: its scalar fields, its headers and its body.
    */
   private void message(JsonParser parser, Message message, Set<String> scalars, String bodyField, String side)
         throws IOException {
      if (parser.currentToken() != JsonToken.START_OBJECT) {
         parser.skipChildren();
         return;
      }
      Set<String> read = new HashSet<>();
      while (parser.nextToken() == JsonToken.FIELD_NAME) {
         String field = parser.currentName();
         JsonToken value = parser.nextToken();
         if (scalars.contains(field) && value.isScalarValue()) {
            once(read, side + "." + field);
            message.scalars.put(field, parser.getValueAsString(""));
         } else if ("headers".equals(field)) {
            once(read, side + "." + field);
            headers(parser, message);
         } else if (bodyField.equals(field)) {
            once(read, side + "." + field);
            body(parser, message);
         } else {
            parser.skipChildren();
         }
      }
   }

   /**
    * The headers of one message, at most {@value #MOST_HEADERS} of them and
    * {@value #MOST_VALUE_CHARACTERS} characters, a repeated one collected, never
    * joined until the message is read.
    */
   private static void headers(JsonParser parser, Message message) throws IOException {
      if (parser.currentToken() != JsonToken.START_ARRAY) {
         parser.skipChildren();
         return;
      }
      while (parser.nextToken() != JsonToken.END_ARRAY) {
         message.headerCount++;
         Map<String, String> header = message.headerCount <= MOST_HEADERS ? pair(parser) : skippedPair(parser);
         String name = header.getOrDefault("name", "").strip().toLowerCase(Locale.ROOT);
         String value = header.getOrDefault("value", "");
         message.headerCharacters += name.length() + (long) value.length();
         if (message.headerCharacters > MOST_VALUE_CHARACTERS) {
            throw new RecordingTooLarge(RecordingTooLarge.Bound.VALUE_CHARACTERS, MOST_VALUE_CHARACTERS);
         }
         if (!name.isEmpty() && !name.startsWith(":")) {
            message.headers.computeIfAbsent(name, unread -> new ArrayList<>()).add(value);
         }
      }
   }

   private static Map<String, String> skippedPair(JsonParser parser) throws IOException {
      parser.skipChildren();
      return Map.of();
   }

   /** The text fields of an object, any nested value skipped. */
   private static Map<String, String> pair(JsonParser parser) throws IOException {
      Map<String, String> pair = new HashMap<>();
      if (parser.currentToken() != JsonToken.START_OBJECT) {
         parser.skipChildren();
         return pair;
      }
      while (parser.nextToken() == JsonToken.FIELD_NAME) {
         String field = parser.currentName();
         JsonToken value = parser.nextToken();
         if (value == JsonToken.VALUE_STRING && ("name".equals(field) || "value".equals(field))) {
            onceIn(pair, "header." + field);
            pair.put(field, parser.getText());
         } else {
            parser.skipChildren();
         }
      }
      return pair;
   }

   private void body(JsonParser parser, Message message) throws IOException {
      Map<String, String> content = new HashMap<>();
      if (parser.currentToken() != JsonToken.START_OBJECT) {
         parser.skipChildren();
         return;
      }
      while (parser.nextToken() == JsonToken.FIELD_NAME) {
         String name = parser.currentName();
         JsonToken value = parser.nextToken();
         if (value == JsonToken.VALUE_STRING && ("text".equals(name) || "encoding".equals(name))) {
            onceIn(content, "body." + name);
            content.put(name, parser.getText());
         } else {
            parser.skipChildren();
         }
      }
      message.body = body(content);
   }

   private Optional<MessageBody> body(Map<String, String> content) {
      String text = content.getOrDefault("text", "");
      boolean encoded = BASE64.equalsIgnoreCase(content.getOrDefault("encoding", ""));
      return (encoded ? decoded(text) : Optional.of(text)).filter(body -> !body.isEmpty() && body.length() <= bodyLimit)
            .map(MessageBody::new);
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

   /**
    * A value or a token count past its bound is a file too large; a nesting past
    * its bound is no HAR. Told apart by the constraint Jackson names.
    */
   private static RuntimeException tooLargeOrNotReadable(StreamConstraintsException pastABound) {
      String message = String.valueOf(pastABound.getMessage());
      if (message.contains("String value length")) {
         return new RecordingTooLarge(RecordingTooLarge.Bound.VALUE_CHARACTERS, MOST_VALUE_CHARACTERS);
      }
      if (message.contains("Token count")) {
         return new RecordingTooLarge(RecordingTooLarge.Bound.TOKENS, MOST_TOKENS);
      }
      return new RecordingNotReadable(pastABound);
   }

   /**
    * The field, the first time the object names it; a second time,
    * {@link RecordingFieldRepeated}. {@code read} keeps only the fields this
    * reader reads, never every key of the object.
    */
   private static String once(Set<String> read, String field) {
      if (read.contains(field)) {
         throw new RecordingFieldRepeated(field);
      }
      read.add(field);
      return field;
   }

   /** As {@link #once}, for the fields already kept in that map. */
   private static void onceIn(Map<String, String> kept, String field) {
      if (kept.containsKey(field.substring(field.indexOf('.') + 1))) {
         throw new RecordingFieldRepeated(field);
      }
   }

   private static void expect(JsonToken token, JsonToken expected) {
      if (token != expected) {
         throw new RecordingNotReadable(null);
      }
   }

   /** What one side of an entry gave: its scalar fields, headers and body. */
   private static final class Message {
      private final Map<String, String> scalars = new HashMap<>();
      private final TreeMap<String, List<String>> headers = new TreeMap<>();
      private Optional<MessageBody> body = Optional.empty();
      private int headerCount;
      private long headerCharacters;

      /** Its headers, the values of a repeated one joined by {@code ", "}. */
      Headers joinedHeaders() {
         TreeMap<String, String> joined = new TreeMap<>();
         headers.forEach((name, values) -> joined.put(name, String.join(JOINED, values)));
         return new Headers(joined);
      }
   }

   /** What one entry gave, a call when it is one. */
   private static final class Entry {
      private final Message request = new Message();
      private final Message response = new Message();

      Optional<RecordedCall> call() {
         String method = request.scalars.getOrDefault("method", "").strip();
         int status = status(response.scalars.getOrDefault("status", ""));
         Optional<URI> url = url(request.scalars.getOrDefault("url", ""));
         if (method.isEmpty() || status < LOWEST_STATUS || status > HIGHEST_STATUS || url.isEmpty()) {
            return Optional.empty();
         }
         URI target = url.get();
         String path = Optional.ofNullable(target.getRawPath()).filter(raw -> !raw.isEmpty()).orElse("/");
         Exchange exchange = new Exchange(
               new ExchangeRequest(
                     new RequestLine(new HttpMethod(method.toUpperCase(Locale.ROOT)),
                           new RequestTarget(path, Optional.ofNullable(target.getRawQuery()))),
                     new HttpMessage(request.joinedHeaders(), request.body)),
               new ExchangeResponse(new StatusCode(status), new HttpMessage(response.joinedHeaders(), response.body)));
         return Optional.of(new RecordedCall(new HostName(target.getHost()), exchange));
      }

      private static int status(String text) {
         try {
            return Integer.parseInt(text.strip());
         } catch (NumberFormatException notAStatus) {
            return 0;
         }
      }
   }
}
