package io.github.qa.foundry.infrastructure.otlp;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import com.google.protobuf.util.JsonFormat;
import io.github.qa.foundry.application.traffic.port.TracesNotReadable;
import io.github.qa.foundry.application.traffic.port.TracesTooLarge;
import io.github.qa.foundry.domain.traffic.BodyAttributes;
import io.github.qa.foundry.domain.traffic.Exchange;
import io.github.qa.foundry.domain.traffic.Reception;
import io.github.qa.foundry.domain.traffic.Span;
import io.github.qa.foundry.domain.traffic.SpanAttributes;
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
import java.util.Base64;
import java.util.HexFormat;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.regex.Pattern;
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
   void keepsTheTraceIdOfSixteenBytesAsHexadecimalInPlaceOfASendersOwnAttribute() {
      io.opentelemetry.proto.trace.v1.Span server = io.opentelemetry.proto.trace.v1.Span.newBuilder()
            .setKind(io.opentelemetry.proto.trace.v1.Span.SpanKind.SPAN_KIND_SERVER)
            .addAttributes(attribute("http.request.method", AnyValue.newBuilder().setStringValue("GET").build()))
            .addAttributes(attribute("url.path", AnyValue.newBuilder().setStringValue("/orders").build()))
            .addAttributes(attribute("http.response.status_code", AnyValue.newBuilder().setIntValue(200).build()))
            .addAttributes(attribute(SpanAttributes.TRACE,
                  AnyValue.newBuilder().setStringValue("ffffffffffffffffffffffffffffffff").build()))
            .build();
      byte[] sixteen = HexFormat.of().parseHex("4BF92F3577B34DA6A3CE929D0E0E4736".toLowerCase());
      ExportTraceServiceRequest request = ExportTraceServiceRequest.newBuilder()
            .addResourceSpans(ResourceSpans.newBuilder()
                  .addScopeSpans(ScopeSpans.newBuilder()
                        .addSpans(server.toBuilder().setTraceId(com.google.protobuf.ByteString.copyFrom(sixteen)))
                        .addSpans(server.toBuilder()
                              .setTraceId(com.google.protobuf.ByteString.copyFrom(new byte[]{1, 2, 3, 4, 5, 6, 7, 8})))
                        .addSpans(server.toBuilder().setTraceId(com.google.protobuf.ByteString.copyFrom(new byte[16])))
                        .addSpans(server)))
            .build();

      List<Span> spans = spans(request.toByteArray());

      assertEquals(
            List.of(Optional.of("4bf92f3577b34da6a3ce929d0e0e4736"), Optional.empty(), Optional.empty(),
                  Optional.empty()),
            new Spans(spans).receive(BodyAttributes.standard()).exchanges().stream()
                  .map(exchange -> exchange.trace().map(trace -> trace.value())).toList());
   }

   @Test
   void eachSpanTakesTheServiceNameOfItsResourceWhateverTheOrderOfItsFields() throws IOException {
      io.opentelemetry.proto.trace.v1.Span server = io.opentelemetry.proto.trace.v1.Span.newBuilder()
            .setKind(io.opentelemetry.proto.trace.v1.Span.SpanKind.SPAN_KIND_SERVER)
            .addAttributes(attribute("http.request.method", AnyValue.newBuilder().setStringValue("GET").build()))
            .addAttributes(attribute("url.path", AnyValue.newBuilder().setStringValue("/orders/A-1").build()))
            .addAttributes(attribute("http.response.status_code", AnyValue.newBuilder().setIntValue(200).build()))
            .addAttributes(attribute("server.address", AnyValue.newBuilder().setStringValue("orders.local").build()))
            .build();
      io.opentelemetry.proto.trace.v1.Span named = server.toBuilder()
            .addAttributes(attribute("service.name", AnyValue.newBuilder().setStringValue("own-svc").build())).build();
      io.opentelemetry.proto.resource.v1.Resource resource = io.opentelemetry.proto.resource.v1.Resource.newBuilder()
            .addAttributes(attribute("host.name", AnyValue.newBuilder().setStringValue("node-1").build()))
            .addAttributes(attribute("service.name", AnyValue.newBuilder().setStringValue("orders-svc").build()))
            .build();
      java.io.ByteArrayOutputStream resourceLast = new java.io.ByteArrayOutputStream();
      resourceLast.write(ResourceSpans.newBuilder()
            .addScopeSpans(ScopeSpans.newBuilder().addSpans(server).addSpans(named)).build().toByteArray());
      resourceLast.write(ResourceSpans.newBuilder().setResource(resource).build().toByteArray());
      java.io.ByteArrayOutputStream export = new java.io.ByteArrayOutputStream();
      com.google.protobuf.CodedOutputStream output = com.google.protobuf.CodedOutputStream.newInstance(export);
      output.writeByteArray(1, resourceLast.toByteArray());
      output.writeByteArray(1,
            ResourceSpans.newBuilder().addScopeSpans(ScopeSpans.newBuilder().addSpans(server)).build().toByteArray());
      output.flush();

      assertEquals(List.of("orders-svc orders.local", "own-svc orders.local", "- orders.local"),
            new Spans(spans(export.toByteArray())).receive(BodyAttributes.standard()).exchanges().stream()
                  .map(exchange -> exchange.flow().service().map(name -> name.value()).orElse("-") + " "
                        + exchange.flow().host().map(host -> host.value()).orElse("-"))
                  .toList());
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
   void refusesAGroupAndAnUnmatchedEndOfGroup() {
      assertThrows(TracesNotReadable.class, () -> spans(new byte[]{0x0C}));
      byte[] endInASpan = ExportTraceServiceRequest.newBuilder()
            .addResourceSpans(ResourceSpans.newBuilder().addScopeSpans(
                  ScopeSpans.newBuilder().addSpans(io.opentelemetry.proto.trace.v1.Span.newBuilder().setKindValue(2))))
            .build().toByteArray();
      // the span's kind field (0x30 0x02) becomes the end of a group (0x34 0x02)
      endInASpan[endInASpan.length - 2] = 0x34;
      assertThrows(TracesNotReadable.class, () -> spans(endInASpan));
   }

   @Test
   void keepsAScalarValueFollowedByAFieldItLeavesOut() {
      AnyValue value = AnyValue.newBuilder().setStringValue("kept")
            .setUnknownFields(com.google.protobuf.UnknownFieldSet.newBuilder()
                  .addField(15, com.google.protobuf.UnknownFieldSet.Field.newBuilder().addVarint(1).build()).build())
            .build();
      byte[] export = export(
            io.opentelemetry.proto.trace.v1.Span.newBuilder().addAttributes(attribute("name", value)).build())
            .toByteArray();

      assertEquals(new SpanAttributes(Map.of("name", "kept")), spans(export).get(0).attributes());
   }

   // An array nested in an array is skipped, never read: however deep, no
   // recursion
   @Test
   void skipsAnArrayNestedInAnArrayHoweverDeep() {
      AnyValue nested = AnyValue.newBuilder().setStringValue("bottom").build();
      for (int depth = 0; depth < 500; depth++) {
         nested = AnyValue.newBuilder().setArrayValue(ArrayValue.newBuilder().addValues(nested)).build();
      }
      AnyValue deep = AnyValue.newBuilder()
            .setArrayValue(ArrayValue.newBuilder().addValues(AnyValue.newBuilder().setIntValue(7)).addValues(nested))
            .build();
      byte[] export = export(
            io.opentelemetry.proto.trace.v1.Span.newBuilder().addAttributes(attribute("deep", deep)).build())
            .toByteArray();

      assertEquals(new SpanAttributes(Map.of("deep", "7")), spans(export).get(0).attributes());
   }

   // §11 Innocuité, AC-01: a Collector's default batch, 8 192 spans of 15
   // attributes, is read whole
   @Test
   void readsADefaultCollectorBatch() {
      ScopeSpans.Builder scope = ScopeSpans.newBuilder();
      List<String> names = List.of("http.request.method", "url.path", "url.query", "url.scheme",
            "http.response.status_code", "server.address", "server.port", "client.address", "user_agent.original",
            "http.route", "network.protocol.version", "http.request.header.accept", "http.request.header.content-type",
            "http.response.header.content-type", "http.request.body.size");
      for (int index = 0; index < 8_192; index++) {
         io.opentelemetry.proto.trace.v1.Span.Builder span = io.opentelemetry.proto.trace.v1.Span.newBuilder()
               .setKindValue(2).setName("GET");
         for (String name : names) {
            span.addAttributes(attribute(name, AnyValue.newBuilder().setStringValue("x").build()));
         }
         scope.addSpans(span);
      }
      byte[] batch = ExportTraceServiceRequest.newBuilder()
            .addResourceSpans(ResourceSpans.newBuilder().addScopeSpans(scope)).build().toByteArray();

      assertEquals(8_192, spans(batch).size());
   }

   // §11 Innocuité: spans and attributes bounded by the bytes read
   @Test
   void refusesMoreSpansThanItsBytesAllow() {
      assertEquals(OtlpProtobufTraces.LEAST,
            spans(export(java.util.Collections.nCopies(OtlpProtobufTraces.LEAST, 2))).size());

      byte[] empty = export(java.util.Collections.nCopies(200_000, 2));
      TracesTooLarge refused = assertThrows(TracesTooLarge.class, () -> spans(empty));
      assertEquals("Too many spans for the bytes of one OTLP export", refused.getMessage());
   }

   @Test
   void refusesMoreAttributesThanItsBytesAllow() {
      AnyValue value = AnyValue.newBuilder().setStringValue("v").build();
      io.opentelemetry.proto.trace.v1.Span.Builder tiny = io.opentelemetry.proto.trace.v1.Span.newBuilder();
      for (int index = 0; index < 300_000; index++) {
         tiny.addAttributes(attribute("k", value));
      }
      byte[] export = export(tiny.build()).toByteArray();

      TracesTooLarge refused = assertThrows(TracesTooLarge.class, () -> spans(export));
      assertEquals("Too many attributes for the bytes of one OTLP export", refused.getMessage());
   }

   @Test
   void countsTheElementsOfAnArrayAsAttributes() {
      ArrayValue.Builder elements = ArrayValue.newBuilder();
      for (int index = 0; index < 300_000; index++) {
         elements.addValues(AnyValue.newBuilder().setStringValue("v"));
      }
      byte[] export = export(io.opentelemetry.proto.trace.v1.Span.newBuilder()
            .addAttributes(attribute("huge", AnyValue.newBuilder().setArrayValue(elements).build())).build())
            .toByteArray();

      assertThrows(TracesTooLarge.class, () -> spans(export));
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

      private static final Pattern IDENTIFIER = Pattern
            .compile("\"(traceId|spanId|parentSpanId)\":\\s*\"([0-9a-f]*)\"");

      /**
       * The recorded session in protobuf: OTLP writes its ids in hexadecimal in JSON,
       * where protobuf's own JSON mapping reads bytes in base64, so they are
       * translated first.
       */
      static byte[] payload() throws IOException, URISyntaxException {
         ExportTraceServiceRequest.Builder request = ExportTraceServiceRequest.newBuilder();
         JsonFormat.parser().merge(
               IDENTIFIER.matcher(json())
                     .replaceAll(found -> "\"" + found.group(1) + "\":\""
                           + Base64.getEncoder().encodeToString(HexFormat.of().parseHex(found.group(2))) + "\""),
               request);
         return request.build().toByteArray();
      }

      /** The recorded session, as the JSON encoding of OTLP writes it. */
      static String json() throws IOException, URISyntaxException {
         return Files.readString(Path.of(
               OtlpProtobufTracesTest.class.getResource("/reference/pastry-session/pastry-session.otlp.json").toURI()));
      }
   }
}
