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

   private List<String> hosts(String content) {
      return servers.hostsOf(new ContractDocument("openapi.yaml", content));
   }
}
