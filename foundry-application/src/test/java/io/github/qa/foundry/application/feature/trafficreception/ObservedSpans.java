package io.github.qa.foundry.application.feature.trafficreception;

import io.github.qa.foundry.domain.traffic.Span;
import io.github.qa.foundry.domain.traffic.SpanAttributes;
import io.github.qa.foundry.domain.traffic.SpanKind;
import java.util.HashMap;
import java.util.Map;
import java.util.Optional;

/**
 * Builds the spans the scenarios name, in business words, with the attributes
 * of OpenTelemetry's HTTP and database conventions, as the OTLP reader gives
 * them.
 */
final class ObservedSpans {
   private ObservedSpans() {
   }

   /**
    * An HTTP server span: {@code GET /pastry/Millefeuille}, its status, its
    * headers and, under the attribute named, its response body.
    */
   static Span httpServer(String request, int status, Map<String, String> headers, String bodyAttribute,
         Optional<String> body) {
      int space = request.indexOf(' ');
      String target = request.substring(space + 1);
      int question = target.indexOf('?');
      Map<String, String> attributes = new HashMap<>(headers);
      attributes.put("http.request.method", request.substring(0, space));
      attributes.put("url.path", question < 0 ? target : target.substring(0, question));
      attributes.put("http.response.status_code", String.valueOf(status));
      attributes.put("http.route", "/pastry/{name}");
      attributes.put("server.address", "api-pastry");
      if (question >= 0) {
         attributes.put("url.query", target.substring(question + 1));
      }
      body.ifPresent(content -> attributes.put(bodyAttribute, content));
      return new Span(SpanKind.SERVER, new SpanAttributes(attributes));
   }

   /**
    * A read of Millefeuille, its response body under OpenTelemetry's attribute.
    */
   static Span millefeuilleRead() {
      return httpServer("GET /pastry/Millefeuille", 200,
            Map.of("http.response.header.content-type", "application/json"), "http.response.body.content",
            Optional.of("{\"name\":\"Millefeuille\",\"price\":4.5}"));
   }

   /** A database query span of the service: a client span, not an HTTP call. */
   static Span databaseQuery() {
      return new Span(SpanKind.CLIENT, new SpanAttributes(Map.of("db.system.name", "postgresql", "db.query.text",
            "select * from pastry where name = $1", "db.namespace", "pastries")));
   }
}
