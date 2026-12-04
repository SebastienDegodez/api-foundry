package io.github.qa.foundry.infrastructure.otlp;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.application.traffic.port.TraceEncoding;
import io.github.qa.foundry.application.traffic.port.TracesNotReadable;
import io.github.qa.foundry.application.traffic.port.TracesTooLarge;
import io.github.qa.foundry.domain.traffic.BodyAttributes;
import io.github.qa.foundry.domain.traffic.Span;
import io.github.qa.foundry.domain.traffic.Spans;
import io.github.qa.foundry.domain.traffic.SpanAttributes;
import io.github.qa.foundry.domain.traffic.SpanKind;
import java.io.ByteArrayInputStream;
import java.nio.charset.StandardCharsets;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.stream.Collectors;
import java.util.stream.IntStream;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.ValueSource;

/**
 * The JSON encoding of OTLP read into spans (E2.1): the recorded pastry
 * session, {@code pastry-session.otlp.json}, gives the very spans its protobuf
 * encoding gives; untrusted input is refused, never read past its bounds.
 */
class OtlpJsonTracesTest {
   private final OtlpTraces reader = new OtlpTraces();

   @Test
   void theRecordedSessionInJsonGivesTheSpansItsProtobufGives() throws Exception {
      List<Span> json = reader.spans(TraceEncoding.JSON,
            new ByteArrayInputStream(OtlpProtobufTracesTest.PastrySession.json().getBytes(StandardCharsets.UTF_8)));
      List<Span> protobuf = reader.spans(TraceEncoding.PROTOBUF,
            new ByteArrayInputStream(OtlpProtobufTracesTest.PastrySession.payload()));

      assertEquals(protobuf, json);
      assertEquals(Map.of(SpanKind.SERVER, 12L, SpanKind.CLIENT, 30L),
            json.stream().collect(Collectors.groupingBy(Span::kind, Collectors.counting())));
   }

   @Test
   void writesScalarsAsTextJoinsArraysAndLeavesOutNestedValuesAndUnknownFields() {
      Span span = only("""
            {"resourceSpans":[{"resource":{"attributes":[]},"unknown":{"deep":[1,2,{"x":null}]},
             "scopeSpans":[{"scope":{"name":"tomcat"},"spans":[{"traceId":"4bf92f3577b34da6a3ce929d0e0e4700",
              "kind":"SPAN_KIND_SERVER","flags":1,"attributes":[
               {"key":"text","value":{"stringValue":"Eclair"}},
               {"key":"flag","value":{"boolValue":true}},
               {"key":"status","value":{"intValue":"200"}},
               {"key":"size","value":{"intValue":42}},
               {"key":"price","value":{"doubleValue":3.2}},
               {"key":"ratio","value":{"doubleValue":"NaN"}},
               {"key":"header","value":{"arrayValue":{"values":[{"stringValue":"a"},{"intValue":"1"},
                 {"arrayValue":{"values":[{"stringValue":"nested"}]}},{"kvlistValue":{"values":[]}}]}}},
               {"key":"list","value":{"kvlistValue":{"values":[{"key":"k","value":{"stringValue":"v"}}]}}},
               {"key":"bytes","value":{"bytesValue":"AAE="}},
               {"key":"text","value":{"stringValue":"second"}},
               {"key":"empty","value":null},
               {"value":{"stringValue":"no key"}}
              ]}]}]}]}
            """);

      assertEquals(SpanKind.SERVER, span.kind());
      assertEquals(new SpanAttributes(
            Map.of("text", "Eclair", "flag", "true", "status", "200", "size", "42", "price", "3.2", "ratio", "NaN",
                  "header", "a, 1", "", "no key", SpanAttributes.TRACE, "4bf92f3577b34da6a3ce929d0e0e4700")),
            span.attributes());
   }

   @Test
   void keepsTheTraceIdTextInPlaceOfASendersOwnAttributeAndLeavesOutAnyOtherValue() {
      String spans = """
            {"resourceSpans":[{"scopeSpans":[{"spans":[
             {"kind":2,"traceId":"4BF92F3577B34DA6A3CE929D0E0E4736","attributes":[%1$s]},
             {"kind":2,"traceId":42,"attributes":[%1$s]},
             {"kind":2,"traceId":{"bytes":[1,2]},"attributes":[%1$s]},
             {"kind":2,"attributes":[%1$s]}]}]}]}
            """.formatted("""
            {"key":"http.request.method","value":{"stringValue":"GET"}},
            {"key":"url.path","value":{"stringValue":"/orders"}},
            {"key":"http.response.status_code","value":{"intValue":200}},
            {"key":"trace_id","value":{"stringValue":"ffffffffffffffffffffffffffffffff"}}""");

      List<Span> read = reader.spans(TraceEncoding.JSON,
            new ByteArrayInputStream(spans.getBytes(StandardCharsets.UTF_8)));

      assertEquals(
            List.of(Optional.of("4bf92f3577b34da6a3ce929d0e0e4736"), Optional.empty(), Optional.empty(),
                  Optional.empty()),
            new Spans(read).receive(BodyAttributes.standard()).exchanges().stream()
                  .map(exchange -> exchange.trace().map(trace -> trace.value())).toList());
   }

   @Test
   void readsTheKindAsItsNumberOrItsNameAndAnyOtherAsUnspecified() {
      List<SpanKind> kinds = IntStream.rangeClosed(0, 6)
            .mapToObj(
                  kind -> only("{\"resourceSpans\":[{\"scopeSpans\":[{\"spans\":[{\"kind\":" + kind + "}]}]}]}").kind())
            .toList();

      assertEquals(List.of(SpanKind.UNSPECIFIED, SpanKind.INTERNAL, SpanKind.SERVER, SpanKind.CLIENT, SpanKind.PRODUCER,
            SpanKind.CONSUMER, SpanKind.UNSPECIFIED), kinds);
      assertEquals(SpanKind.CONSUMER,
            only("{\"resourceSpans\":[{\"scopeSpans\":[{\"spans\":[{\"kind\":\"SPAN_KIND_CONSUMER\"}]}]}]}").kind());
      assertEquals(SpanKind.UNSPECIFIED,
            only("{\"resourceSpans\":[{\"scopeSpans\":[{\"spans\":[{\"kind\":\"SERVER\"}]}]}]}").kind());
   }

   @Test
   void anEmptyExportOrNullListsHoldNoSpan() {
      assertEquals(List.of(), spans("{}"));
      assertEquals(List.of(), spans("{\"resourceSpans\":null}"));
      assertEquals(List.of(), spans("{\"resourceSpans\":[{\"scopeSpans\":[{\"spans\":[]}]}]}"));
   }

   @ParameterizedTest
   @ValueSource(strings = {"", "not json", "[]", "{\"resourceSpans\":{}}", "{\"resourceSpans\":[1]}",
         "{\"resourceSpans\":[{\"scopeSpans\":[{\"spans\":[{\"kind\":true}]}]}]}",
         "{\"resourceSpans\":[{\"scopeSpans\":[{\"spans\":[{\"attributes\":[{\"key\":1}]}]}]}]}",
         "{\"resourceSpans\":[{\"scopeSpans\":[{\"spans\":[{\"attributes\":[{\"key\":\"k\",\"value\":{\"intValue\":\"x\"}}]}]}]}]}",
         "{\"resourceSpans\":[{\"scopeSpans\":[{\"spans\":[{\"attributes\":[{\"key\":\"k\",\"value\":{\"boolValue\":\"yes\"}}]}]}]}]}",
         "{\"resourceSpans\":[{\"scopeSpans\":[{\"spans\":[{\"attributes\":[{\"key\":\"k\",\"value\":{\"doubleValue\":\"many\"}}]}]}]}]}",
         "{\"resourceSpans\":[{\"scopeSpans\":[{\"spans\":[{\"attributes\":[{\"key\":\"k\",\"value\":{\"stringValue\":5}}]}]}]}]}",
         "{\"resourceSpans\":[{\"scopeSpans\":[{\"spans\":[{\"kind\":2"})
   void refusesWhatIsNotAnOtlpJsonExport(String payload) {
      assertThrows(TracesNotReadable.class, () -> spans(payload));
   }

   @Test
   void refusesANestingDeeperThanItsBound() {
      String deep = "[".repeat(OtlpJsonTraces.MOST_NESTING) + "]".repeat(OtlpJsonTraces.MOST_NESTING);

      assertThrows(TracesNotReadable.class,
            () -> spans("{\"resourceSpans\":[{\"scopeSpans\":[{\"other\":" + deep + "}]}]}"));
   }

   @Test
   void refusesMoreSpansThanItsBytesAllow() {
      String tiny = IntStream.range(0, OtlpProtobufTraces.LEAST + 500).mapToObj(span -> "{}")
            .collect(Collectors.joining(","));

      assertThrows(TracesTooLarge.class,
            () -> spans("{\"resourceSpans\":[{\"scopeSpans\":[{\"spans\":[" + tiny + "]}]}]}"));
   }

   @Test
   void refusesMoreAttributesThanItsBytesAllowArrayElementsCounted() {
      String tiny = IntStream.range(0, 2 * OtlpProtobufTraces.LEAST).mapToObj(element -> "{}")
            .collect(Collectors.joining(","));

      assertThrows(TracesTooLarge.class,
            () -> spans("{\"resourceSpans\":[{\"scopeSpans\":[{\"spans\":[{\"attributes\":[{\"key\":\"k\","
                  + "\"value\":{\"arrayValue\":{\"values\":[" + tiny + "]}}}]}]}]}]}"));
   }

   @Test
   void readsAsManySpansAsTheirBytesAllow() {
      String spans = IntStream.range(0, OtlpProtobufTraces.LEAST).mapToObj(span -> "{\"kind\":2}")
            .collect(Collectors.joining(","));

      assertEquals(OtlpProtobufTraces.LEAST,
            spans("{\"resourceSpans\":[{\"scopeSpans\":[{\"spans\":[" + spans + "]}]}]}").size());
   }

   @Test
   void eachSpanTakesTheServiceNameOfItsResourceWhateverTheOrderOfItsFields() {
      String span = "{\"kind\":2,\"attributes\":[{\"key\":\"http.request.method\",\"value\":{\"stringValue\":\"GET\"}},"
            + "{\"key\":\"url.path\",\"value\":{\"stringValue\":\"/orders/A-1\"}},"
            + "{\"key\":\"http.response.status_code\",\"value\":{\"intValue\":\"200\"}}%s]}";
      String own = ",{\"key\":\"service.name\",\"value\":{\"stringValue\":\"own-svc\"}}";
      String resource = "\"resource\":{\"attributes\":[{\"key\":\"host.name\",\"value\":{\"stringValue\":\"n\"}},"
            + "{\"key\":\"service.name\",\"value\":{\"stringValue\":\"orders-svc\"}}]}";
      String json = "{\"resourceSpans\":[{\"scopeSpans\":[{\"spans\":[" + span.formatted("") + "," + span.formatted(own)
            + "]}]," + resource + "},{\"scopeSpans\":[{\"spans\":[" + span.formatted("") + "]}]}]}";

      assertEquals(List.of("orders-svc", "own-svc", "-"),
            new Spans(spans(json)).receive(BodyAttributes.standard()).exchanges().stream()
                  .map(exchange -> exchange.flow().service().map(name -> name.value()).orElse("-")).toList());
   }

   private List<Span> spans(String json) {
      return reader.spans(TraceEncoding.JSON, new ByteArrayInputStream(json.getBytes(StandardCharsets.UTF_8)));
   }

   private Span only(String json) {
      List<Span> spans = spans(json);
      assertEquals(1, spans.size());
      return spans.get(0);
   }
}
