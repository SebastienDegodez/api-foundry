package io.github.qa.foundry.domain.traffic;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.TreeMap;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;
import org.junit.jupiter.api.Test;

/**
 * The rules of a recording no acceptance criterion spells out value by value
 * (E2.17, §11 Données): which headers carry a credential, when a value is
 * masked, and which calls a recording keeps.
 */
class RecordingTest {
   private static final ServedHosts PASTRY = ServedHosts.named(
         List.of("API-Pastry.preprod.local", " ", "api-orders.preprod.local"),
         Map.of("API-Pastry.preprod.local", List.of(" Subscription-Key ", " "), " ", List.of("ignored")));

   @ParameterizedTest(name = "{0}: «{1}» exposed: {2}")
   @CsvSource(delimiter = '|', value = {"authorization|Bearer eyJhbGciOiJIUzI1NiJ9.e30.c2VjcmV0|true",
         "authorization|Basic Y2xhaXJlOnNlY3JldA==|true", "authorization|eyJhbGciOiJIUzI1NiJ9|true",
         "authorization|Bearer|false", "authorization|''|false", "authorization|Bearer ********|false",
         "authorization|•••••••• |false", "authorization|xxxxXXXX|false", "authorization|Bearer ####.##|false",
         "authorization|[REDACTED]|false", "authorization|Bearer <masked>|false", "authorization|(hidden)|false",
         "authorization|{removed}|false", "authorization|FILTERED|false", "authorization|Bearer redacted-token|true",
         "proxy-authorization|Basic Zm9vOmJhcg==|true", "cookie|SESSION=8f14e45f|true", "cookie|***|false",
         "set-cookie|SESSION=8f14e45f; HttpOnly|true", "x-api-key|k-123456|true", "x-auth-token|t0k3n|true",
         "x-foundry-token|fdy_5b0e9c71d4a2e83f2a|true", "x-csrf-token|c5f3a9|true",
         "x-amz-security-token|IQoJb3JpZ2luX2Vj|true", "api-key|k-1|true", "ocp-apim-subscription-key|0a1b2c|true",
         "x-goog-api-key|AIzaSy0|true", "authorization|'***, ***'|false", "authorization|'***, Bearer eyJ0'|true",
         "accept|application/json|false", "x-request-id|4bf92f3577b34da6|false"})
   void aCredentialHeaderIsExposedUnlessItsValueIsMasked(String name, String value, boolean exposed) {
      Recording recording = new Recording(List.of(call("api-pastry.preprod.local", Map.of(name, value), Map.of())),
            new IgnoredEntries(0));

      assertEquals(exposed, recording.exposedCredentials().any());
      assertEquals(exposed ? List.of(name) : List.of(), recording.exposedCredentials().headers());
   }

   @Test
   void theExposedHeadersOfRequestsAndResponsesAreNamedOnceSorted() {
      Recording recording = new Recording(List.of(
            call("api-pastry.preprod.local", Map.of("x-api-key", "k-1", "authorization", "Bearer a.b.c"),
                  Map.of("set-cookie", "SESSION=1")),
            call("cdn.preprod.local", Map.of("authorization", "Bearer d.e.f"), Map.of())), new IgnoredEntries(0));

      assertEquals(List.of("authorization", "set-cookie", "x-api-key"), recording.exposedCredentials().headers());
   }

   @Test
   void onlyTheCallsToAServedHostAreKeptWithoutTheirCredentialHeaders() {
      Recording recording = new Recording(
            List.of(
                  call("api-pastry.preprod.local", Map.of("authorization", "Bearer ***", "accept", "application/json"),
                        Map.of("set-cookie", "[REDACTED]", "content-type", "application/json")),
                  call("cdn.preprod.local", Map.of(), Map.of()), call("API-PASTRY.preprod.local", Map.of(), Map.of())),
            new IgnoredEntries(2));

      RecordingImport imported = recording.within(PASTRY);

      assertEquals(2, imported.exchanges().count());
      assertEquals(3, imported.ignored().count());
      assertTrue(imported.any());
      Exchange kept = imported.exchanges().stream().findFirst().orElseThrow();
      assertEquals(Map.of("accept", "application/json"), kept.request().message().headers().values());
      assertEquals(Map.of("content-type", "application/json"), kept.response().message().headers().values());
      assertEquals(kept.request().line(), recording.calls().get(0).exchange().request().line());
      assertEquals(Optional.of(new MessageBody("{}")), kept.response().message().body());
      assertEquals(new Reception(imported.exchanges(), new IgnoredSpans(0)).ignored(), imported.reception().ignored());
      assertEquals(2, imported.reception().exchanges().count());
   }

   @Test
   void aRecordingWithoutCallInScopeGivesNothing() {
      RecordingImport imported = new Recording(List.of(call("cdn.preprod.local", Map.of(), Map.of())),
            new IgnoredEntries(0)).within(ServedHosts.named(List.of()));

      assertFalse(imported.any());
      assertEquals(1, imported.ignored().count());
   }

   @ParameterizedTest(name = "?{0}: exposed {1}, kept {2}")
   @CsvSource(delimiter = '|', value = {"api_key=k-123&size=S|api_key|size=S",
         "size=S&Access_Token=eyJ0|access_token|size=S",
         "X-Amz-Signature=3f2a&X-Amz-Credential=AKIA%2F1|x-amz-credential,x-amz-signature|''",
         "code=FR&key=k1&token=t1&sig=s1&signature=s2|''|code=FR&key=k1&token=t1&sig=s1&signature=s2",
         "subscription-key=abc&size=S|subscription-key|size=S", "Subscription-Key=%2A%2A%2A&size=S|''|size=S",
         "api_key=&apikey=xxxx|''|''", "access_token=redacted|''|''", "size=S&keyword=k|''|size=S&keyword=k",
         "apikey=1&apikey=***|apikey|''", "%ZZ=1&api_key=%ZZ|api_key|%ZZ=1"})
   void aCredentialQueryParameterIsExposedUnlessMaskedAndNeverKept(String query, String exposed, String kept) {
      Recording recording = new Recording(List.of(call("api-pastry.preprod.local", "/pastry?" + query)),
            new IgnoredEntries(0));

      assertEquals(exposed.isEmpty() ? List.of() : List.of(exposed.split(",")),
            recording.exposedCredentials(PASTRY).queryParameters());
      assertEquals(!exposed.isEmpty(), recording.exposedCredentials(PASTRY).any());
      assertEquals(kept.isEmpty() ? Optional.empty() : Optional.of(kept),
            recording.within(PASTRY).exchanges().stream().findFirst().orElseThrow().request().line().target().query());
   }

   @Test
   void aNameAContractDeclaresIsACredentialOnlyForThatTeamSpace() {
      Recording recording = new Recording(List.of(call("api-pastry.preprod.local", "/pastry?subscription-key=abc")),
            new IgnoredEntries(0));

      assertEquals(List.of(), recording.exposedCredentials().queryParameters());
      assertEquals(List.of("subscription-key"), recording.exposedCredentials(PASTRY).queryParameters());
      assertEquals(java.util.Set.of("access_token", "api_key", "apikey", "x-amz-signature", "x-amz-credential",
            "x-amz-security-token"), CredentialQuery.standard().names());
   }

   @Test
   void aNameOneContractDeclaresIsNoCredentialAtAHostThatContractIsNotServedAt() {
      Recording recording = new Recording(List.of(call("api-orders.preprod.local", "/orders?subscription-key=abc")),
            new IgnoredEntries(0));

      assertEquals(List.of(), recording.exposedCredentials(PASTRY).queryParameters());
      assertEquals(Optional.of("subscription-key=abc"),
            recording.within(PASTRY).exchanges().stream().findFirst().orElseThrow().request().line().target().query());
   }

   @Test
   void aQueryWithoutCredentialIsKeptAsItIs() {
      RecordingImport imported = new Recording(List.of(call("api-pastry.preprod.local", "/pastry")),
            new IgnoredEntries(0)).within(PASTRY);

      assertEquals(Optional.empty(),
            imported.exchanges().stream().findFirst().orElseThrow().request().line().target().query());
   }

   @Test
   void aHostNameIsLowerCaseAndNeverBlank() {
      assertEquals(new HostName("api-pastry.preprod.local"), new HostName(" API-Pastry.Preprod.Local "));
      assertThrows(IllegalArgumentException.class, () -> new HostName("  "));
      assertTrue(PASTRY.serves(new HostName("api-pastry.preprod.local")));
      assertEquals(2, PASTRY.hosts().size());
   }

   private static RecordedCall call(String host, String target) {
      int question = target.indexOf('?');
      RecordedCall call = call(host, Map.of(), Map.of());
      return new RecordedCall(call.host(),
            new Exchange(new ExchangeRequest(
                  new RequestLine(new HttpMethod("GET"),
                        new RequestTarget(question < 0 ? target : target.substring(0, question),
                              question < 0 ? Optional.empty() : Optional.of(target.substring(question + 1)))),
                  call.exchange().request().message()), call.exchange().response()));
   }

   private static RecordedCall call(String host, Map<String, String> request, Map<String, String> response) {
      return new RecordedCall(new HostName(host),
            new Exchange(
                  new ExchangeRequest(
                        new RequestLine(new HttpMethod("GET"),
                              new RequestTarget("/pastry/Millefeuille", Optional.empty())),
                        new HttpMessage(new Headers(new TreeMap<>(request)), Optional.empty())),
                  new ExchangeResponse(new StatusCode(200),
                        new HttpMessage(new Headers(new TreeMap<>(response)), Optional.of(new MessageBody("{}"))))));
   }
}
