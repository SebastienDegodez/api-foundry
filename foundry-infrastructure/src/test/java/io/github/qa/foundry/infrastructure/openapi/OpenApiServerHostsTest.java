package io.github.qa.foundry.infrastructure.openapi;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.domain.design.ContractDocument;
import java.io.IOException;
import java.nio.charset.StandardCharsets;
import java.util.List;
import org.junit.jupiter.api.Test;

/** The hosts an OpenAPI document's servers name (E2.17). */
class OpenApiServerHostsTest {
   private final OpenApiServerHosts servers = new OpenApiServerHosts();

   @Test
   void theReferenceContractIsServedOnTheApiPastryHost() throws IOException {
      String content = new String(OpenApiServerHostsTest.class
            .getResourceAsStream("/reference/pastry-session-har/api-pastry-har.yaml").readAllBytes(),
            StandardCharsets.UTF_8);

      assertEquals(List.of("api-pastry.preprod.local"), hosts(content));
      assertEquals(List.of("subscription-key"),
            servers.queryKeysOf(new ContractDocument("api-pastry-har.yaml", content)));
   }

   @Test
   void rootPathAndOperationServersAreReadAVariableTakingItsDefault() {
      String content = """
            openapi: 3.0.3
            servers:
              - url: https://{env}.Pastry.local:{port}/v2
                variables:
                  env: {default: preprod}
                  port: {default: "8443"}
              - url: /relative
              - url: http://bad host
            paths:
              /pastry:
                servers:
                  - url: http://paths.local
                parameters: []
                summary: pastries
                get:
                  servers:
                    - url: http://operation.local
                    - url: https://preprod.pastry.local
            """;

      assertEquals(List.of("preprod.pastry.local", "paths.local", "operation.local"), hosts(content));
   }

   @Test
   void aDocumentWithoutServersOrNotReadableGivesNoHost() {
      assertEquals(List.of(), hosts("openapi: 3.0.3\npaths: {}\n"));
      assertEquals(List.of(), hosts(": : not yaml ["));
      assertEquals(List.of(), hosts(""));
      assertEquals(List.of(), hosts("servers: 12\npaths: []\n"));
   }

   @Test
   void theApiKeysDeclaredInTheQueryAreNamedTheOthersNot() {
      String content = """
            openapi: 3.0.3
            paths: {}
            components:
              securitySchemes:
                subscription: {type: apiKey, in: query, name: subscription-key}
                header: {type: apiKey, in: header, name: X-Api-Key}
                cookie: {type: apiKey, in: cookie, name: session}
                bearer: {type: http, scheme: bearer}
                unnamed: {type: apiKey, in: query}
            securityDefinitions:
              legacy: {type: apiKey, in: query, name: " legacy_key "}
            """;
      ContractDocument document = new ContractDocument("openapi.yaml", content);

      assertEquals(List.of("subscription-key", "legacy_key"), servers.queryKeysOf(document));
      assertEquals(List.of(), servers.queryKeysOf(new ContractDocument("openapi.yaml", ": : not yaml [")));
      assertEquals(List.of(), servers.queryKeysOf(new ContractDocument("openapi.yaml", "components: 12\n")));
   }

   private List<String> hosts(String content) {
      return servers.hostsOf(new ContractDocument("openapi.yaml", content));
   }
}
