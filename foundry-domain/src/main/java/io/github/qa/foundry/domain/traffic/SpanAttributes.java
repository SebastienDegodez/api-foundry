package io.github.qa.foundry.domain.traffic;

import java.util.Locale;
import java.util.Map;
import java.util.Optional;
import java.util.TreeMap;
import java.util.stream.Collectors;

/**
 * The attributes of a span by name, each written as text, read after the HTTP
 * semantic conventions of OpenTelemetry ({@code http.request.method},
 * {@code url.path}, {@code url.query}, {@code http.response.status_code},
 * {@code http.request.header.<name>}, {@code http.response.header.<name>},
 * {@code server.address}), its service ({@code service.name}) and the team's
 * body attributes (E2.2, E2.4, E2.7).
 */
public final class SpanAttributes {
   static final String METHOD = "http.request.method";
   private static final String PATH = "url.path";
   private static final String QUERY = "url.query";
   private static final String STATUS = "http.response.status_code";
   private static final String REQUEST_HEADER = "http.request.header.";
   private static final String RESPONSE_HEADER = "http.response.header.";
   /** The service of the span, its resource's as the OTLP reader gives it. */
   public static final String SERVICE = "service.name";
   private static final String HOST = "server.address";
   /** The trace id of the span, as the OTLP reader gives it (E2.9). */
   public static final String TRACE = "trace_id";
   private static final String STATUS_CODE = "[1-5]\\d\\d";

   private final Map<String, String> attributes;

   public SpanAttributes(Map<String, String> attributes) {
      this.attributes = Map.copyOf(attributes);
   }

   /** Its method and target: none without {@code url.path}. */
   Optional<RequestLine> requestLine() {
      return value(METHOD).flatMap(method -> value(PATH)
            .map(path -> new RequestLine(new HttpMethod(method), new RequestTarget(path, value(QUERY)))));
   }

   /** Its status code: none without a status between 100 and 599. */
   Optional<StatusCode> status() {
      return value(STATUS).filter(status -> status.matches(STATUS_CODE)).map(Integer::valueOf).map(StatusCode::new);
   }

   /**
    * Where its exchange comes from: the flow its {@code service.name} and
    * {@code server.address} name, and its trace (E2.4, E2.9).
    */
   ExchangeOrigin origin() {
      return new ExchangeOrigin(Flow.observed(value(SERVICE), value(HOST)), value(TRACE).flatMap(TraceId::read));
   }

   HttpMessage request(AttributeNames body) {
      return message(REQUEST_HEADER, body);
   }

   HttpMessage response(AttributeNames body) {
      return message(RESPONSE_HEADER, body);
   }

   private HttpMessage message(String headerPrefix, AttributeNames body) {
      return new HttpMessage(headers(headerPrefix),
            body.stream().flatMap(name -> value(name).stream()).findFirst().map(MessageBody::new));
   }

   /**
    * The headers of one side by lower-case name; two attributes that differ only
    * by case keep the value of the first in name order ({@code Accept} before
    * {@code accept}).
    */
   private Headers headers(String prefix) {
      return new Headers(attributes.entrySet().stream().filter(attribute -> attribute.getKey().startsWith(prefix))
            .sorted(Map.Entry.comparingByKey()).collect(
                  Collectors.toMap(attribute -> attribute.getKey().substring(prefix.length()).toLowerCase(Locale.ROOT),
                        Map.Entry::getValue, (first, second) -> first, TreeMap::new)));
   }

   private Optional<String> value(String name) {
      return Optional.ofNullable(attributes.get(name)).map(String::strip).filter(value -> !value.isEmpty());
   }

   @Override
   public boolean equals(Object other) {
      return other instanceof SpanAttributes same && attributes.equals(same.attributes);
   }

   @Override
   public int hashCode() {
      return attributes.hashCode();
   }
}
