package io.github.qa.foundry.infrastructure.otlp;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import com.google.protobuf.util.JsonFormat;
import io.github.qa.foundry.application.traffic.port.TracesNotReadable;
import io.github.qa.foundry.domain.traffic.BodyAttributes;
import io.github.qa.foundry.domain.traffic.Exchange;
import io.github.qa.foundry.domain.traffic.Reception;
import io.github.qa.foundry.domain.traffic.Span;
import io.github.qa.foundry.domain.traffic.SpanKind;
import io.github.qa.foundry.domain.traffic.Spans;
import io.opentelemetry.proto.collector.trace.v1.ExportTraceServiceRequest;
import io.opentelemetry.proto.common.v1.AnyValue;
import io.opentelemetry.proto.common.v1.ArrayValue;
import io.opentelemetry.proto.common.v1.KeyValue;
import io.opentelemetry.proto.common.v1.KeyValueList;
import io.opentelemetry.proto.trace.v1.ResourceSpans;
import io.opentelemetry.proto.trace.v1.ScopeSpans;
import java.io.IOException;
import java.net.URISyntaxException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.stream.Collectors;
import org.junit.jupiter.api.Test;

/**
 * The OTLP protobuf encoding read into spans (E2.1, E2.7), with the recorded
 * traces of a pastry session, {@code pastry-session.otlp.json}: 12 HTTP server
 * spans of API Pastry, 11 carrying their response body under the alias
 * {@code response_body}, and 30 database query spans.
 */
class OtlpProtobufTracesTest {
   private final OtlpProtobufTraces reader = new OtlpProtobufTraces();

   @Test
   void theRecordedSessionGivesTwelveServerSpansAndThirtyDatabaseSpans() throws Exception {
      List<Span> spans = spans(PastrySession.payload());

      Map<SpanKind, Long> kinds = spans.stream().collect(Collectors.groupingBy(Span::kind, Collectors.counting()));
      assertEquals(Map.of(SpanKind.SERVER, 12L, SpanKind.CLIENT, 30L), kinds);

      Reception reception = new Spans(spans)
            .receive(BodyAttributes.withAliases(List.of("request_body"), List.of("response_body")));
      assertEquals(List.of(12, 30, 1L), List.of(reception.exchanges().count(), reception.ignored().count(),
            reception.exchanges().incompleteCount()));
      Exchange millefeuille = reception.exchanges().stream().findFirst().orElseThrow();
      assertEquals("GET /pastry/Millefeuille 200", millefeuille.request().line().method().value() + " "
            + millefeuille.request().line().target().path() + " " + millefeuille.response().status().value());
      assertEquals("application/json", millefeuille.response().message().headers().values().get("content-type"));
      assertEquals(Optional.of(
            "{\"name\":\"Millefeuille\",\"description\":\"Delicieux Millefeuille\",\"size\":\"L\",\"price\":4.5,\"status\":\"available\"}"),
            millefeuille.response().message().body().map(body -> body.content()));
   }

   @Test
   void writesScalarsAsTextJoinsArraysAndLeavesOutNestedValues() {
      ExportTraceServiceRequest request = export(io.opentelemetry.proto.trace.v1.Span.newBuilder()
            .setKind(io.opentelemetry.proto.trace.v1.Span.SpanKind.SPAN_KIND_SERVER)
            .addAttributes(attribute("http.request.method", AnyValue.newBuilder().setStringValue("GET").build()))
            .addAttributes(attribute("http.response.status_code", AnyValue.newBuilder().setIntValue(200).build()))
            .addAttributes(attribute("url.path", AnyValue.newBuilder().setStringValue("/pastry").build()))
            .addAttributes(attribute("http.request.header.accept",
                  AnyValue.newBuilder()
                        .setArrayValue(ArrayValue.newBuilder()
                              .addValues(AnyValue.newBuilder().setStringValue("application/json"))
                              .addValues(AnyValue.newBuilder().setBoolValue(true))
                              .addValues(AnyValue.newBuilder().setDoubleValue(0.5))
                              .addValues(AnyValue.newBuilder().setArrayValue(ArrayValue.getDefaultInstance())))
                        .build()))
            .addAttributes(
                  attribute("nested", AnyValue.newBuilder().setKvlistValue(KeyValueList.getDefaultInstance()).build()))
            .addAttributes(attribute("url.path", AnyValue.newBuilder().setStringValue("/second").build())).build());

      Exchange exchange = new Spans(spans(request.toByteArray())).receive(BodyAttributes.standard()).exchanges()
            .stream().findFirst().orElseThrow();

      assertEquals("/pastry", exchange.request().line().target().path());
      assertEquals(Map.of("accept", "application/json, true, 0.5"), exchange.request().message().headers().values());
   }

   @Test
   void readsEveryKindOfSpan() {
      List<SpanKind> kinds = spans(export(List.of(0, 1, 2, 3, 4, 5, 9))).stream().map(Span::kind).toList();

      assertEquals(List.of(SpanKind.UNSPECIFIED, SpanKind.INTERNAL, SpanKind.SERVER, SpanKind.CLIENT, SpanKind.PRODUCER,
            SpanKind.CONSUMER, SpanKind.UNSPECIFIED), kinds);
   }

   @Test
   void refusesWhatIsNotAnOtlpExport() {
      assertThrows(TracesNotReadable.class, () -> spans("{\"resourceSpans\": []}".getBytes(StandardCharsets.UTF_8)));
   }

   @Test
   void refusesAnExportNestedTooDeep() {
      AnyValue nested = AnyValue.newBuilder().setStringValue("bottom").build();
      for (int depth = 0; depth < OtlpProtobufTraces.NESTING_LIMIT; depth++) {
         nested = AnyValue.newBuilder().setArrayValue(ArrayValue.newBuilder().addValues(nested)).build();
      }
      byte[] bomb = export(
            io.opentelemetry.proto.trace.v1.Span.newBuilder().addAttributes(attribute("deep", nested)).build())
            .toByteArray();

      assertThrows(TracesNotReadable.class, () -> spans(bomb));
   }

   private static ExportTraceServiceRequest export(io.opentelemetry.proto.trace.v1.Span span) {
      return ExportTraceServiceRequest.newBuilder()
            .addResourceSpans(ResourceSpans.newBuilder().addScopeSpans(ScopeSpans.newBuilder().addSpans(span))).build();
   }

   private static byte[] export(List<Integer> kinds) {
      ScopeSpans.Builder scope = ScopeSpans.newBuilder();
      kinds.forEach(kind -> scope.addSpans(io.opentelemetry.proto.trace.v1.Span.newBuilder().setKindValue(kind)));
      return ExportTraceServiceRequest.newBuilder().addResourceSpans(ResourceSpans.newBuilder().addScopeSpans(scope))
            .build().toByteArray();
   }

   private static KeyValue attribute(String key, AnyValue value) {
      return KeyValue.newBuilder().setKey(key).setValue(value).build();
   }

   /** The recorded session, read from the JSON encoding of OTLP. */
   private List<Span> spans(byte[] payload) {
      return reader.spans(new java.io.ByteArrayInputStream(payload));
   }

   static final class PastrySession {
      private PastrySession() {
      }

      static byte[] payload() throws IOException, URISyntaxException {
         Path file = Path.of(
               OtlpProtobufTracesTest.class.getResource("/reference/pastry-session/pastry-session.otlp.json").toURI());
         ExportTraceServiceRequest.Builder request = ExportTraceServiceRequest.newBuilder();
         JsonFormat.parser().merge(Files.readString(file), request);
         return request.build().toByteArray();
      }
   }
}
