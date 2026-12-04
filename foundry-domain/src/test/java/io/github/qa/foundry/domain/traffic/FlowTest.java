package io.github.qa.foundry.domain.traffic;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import java.util.List;
import java.util.Map;
import java.util.Optional;
import org.junit.jupiter.api.Test;

/**
 * The flow of an exchange (E2.4): the service.name and server.address of its
 * span, untrusted text bounded (§11 Données).
 */
class FlowTest {
   @Test
   void aServerSpanGivesTheServiceAndTheHostOfItsFlow() {
      Exchange exchange = new Span(SpanKind.SERVER,
            new SpanAttributes(
                  Map.of("http.request.method", "GET", "url.path", "/orders/A-1", "http.response.status_code", "200",
                        "service.name", " orders-svc ", "server.address", "Orders.Local")))
            .exchange(BodyAttributes.standard()).orElseThrow();

      assertEquals(new Flow(Optional.of(new ServiceName("orders-svc")), Optional.of(new HostName("orders.local"))),
            exchange.flow());
      assertEquals("/orders/A-1", exchange.request().line().target().path());
      assertEquals(200, exchange.response().status().value());
   }

   @Test
   void aBlankOrTooLongServiceOrHostReadsAsUnknownNeverCut() {
      assertEquals(
            List.of(Flow.unnamed(), Flow.unnamed(),
                  new Flow(Optional.of(new ServiceName("s".repeat(255))), Optional.of(new HostName("h".repeat(253))))),
            List.of(Flow.observed(Optional.of(" "), Optional.of(" ")),
                  Flow.observed(Optional.of("s".repeat(256)), Optional.of("h".repeat(254))),
                  Flow.observed(Optional.of("s".repeat(255)), Optional.of("h".repeat(253)))));
      assertThrows(IllegalArgumentException.class, () -> new ServiceName(" "));
      assertThrows(IllegalArgumentException.class, () -> new ServiceName("s".repeat(256)));
      assertEquals(Optional.of(new ServiceName("s")), ServiceName.read(" s "));
   }

   @Test
   void anExchangeWithoutFlowIsUnnamedAndKeepsItsFlowWithoutCredentials() {
      Exchange unnamed = new Exchange(
            new ExchangeRequest(new RequestLine(new HttpMethod("GET"), new RequestTarget("/a", Optional.empty())),
                  new HttpMessage(new Headers(new java.util.TreeMap<>()), Optional.empty())),
            new ExchangeResponse(new StatusCode(200),
                  new HttpMessage(new Headers(new java.util.TreeMap<>()), Optional.empty())));
      assertEquals(Flow.unnamed(), unnamed.flow());

      Flow named = Flow.observed(Optional.of("orders-svc"), Optional.empty());
      assertEquals(named, new Exchange(named, unnamed.call()).withoutCredentials(CredentialQuery.standard()).flow());
   }
}
