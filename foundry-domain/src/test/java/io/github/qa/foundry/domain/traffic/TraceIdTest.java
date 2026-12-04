package io.github.qa.foundry.domain.traffic;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import java.util.Map;
import java.util.Optional;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.ValueSource;
import org.junit.jupiter.api.Test;

/**
 * The trace id an exchange keeps of its span (E2.9): 32 hexadecimal characters,
 * not all zero; any other text reads as absent, never cut nor completed.
 */
class TraceIdTest {
   @Test
   void aTraceIdIsReadInAnyCaseAndKeptInLowerCase() {
      assertEquals(Optional.of(new TraceId("4bf92f3577b34da6a3ce929d0e0e4736")),
            TraceId.read(" 4BF92F3577B34DA6A3CE929D0E0E4736 "));
   }

   @ParameterizedTest
   @ValueSource(strings = {"", "4bf92f3577b34da6a3ce929d0e0e473", "4bf92f3577b34da6a3ce929d0e0e47360",
         "4bf92f3577b34da6a3ce929d0e0e473g", "00000000000000000000000000000000"})
   void anyOtherTextReadsAsAbsent(String text) {
      assertEquals(Optional.empty(), TraceId.read(text));
   }

   @Test
   void aTraceIdIsNeverBuiltFromAnotherValue() {
      assertThrows(IllegalArgumentException.class, () -> new TraceId("4BF92F3577B34DA6A3CE929D0E0E4736"));
      assertThrows(IllegalArgumentException.class, () -> new TraceId("0".repeat(32)));
   }

   @Test
   void anExchangeKeepsTheTraceOfItsSpan() {
      Map<String, String> call = Map.of("http.request.method", "GET", "url.path", "/orders",
            "http.response.status_code", "200", SpanAttributes.TRACE, "4bf92f3577b34da6a3ce929d0e0e4736");

      Exchange exchange = new Spans(java.util.List.of(new Span(SpanKind.SERVER, new SpanAttributes(call))))
            .receive(BodyAttributes.standard()).exchanges().stream().findFirst().orElseThrow();

      assertEquals(Optional.of("4bf92f3577b34da6a3ce929d0e0e4736"), exchange.trace().map(TraceId::value));
   }
}
