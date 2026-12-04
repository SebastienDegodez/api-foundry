package io.github.qa.foundry.infrastructure.openapi;

import static org.junit.jupiter.api.Assertions.assertDoesNotThrow;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertNull;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import com.sun.net.httpserver.HttpServer;
import io.github.qa.foundry.application.design.port.ContractNotSupported;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.swagger.v3.parser.core.models.ParseOptions;
import io.swagger.v3.parser.core.models.SwaggerParseResult;
import java.io.IOException;
import java.net.InetSocketAddress;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.List;
import java.util.Optional;
import java.util.concurrent.atomic.AtomicInteger;
import org.junit.jupiter.api.AfterEach;
import org.junit.jupiter.api.BeforeEach;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.io.TempDir;

/**
 * A contract is hostile input (§11 Isolation): a {@code $ref} to a URL or to a
 * file of the server is never followed, by any swagger-parser reader of
 * Foundry: a resolving reader refuses the document, a non-resolving one keeps
 * the reference as written. A local server counts the requests it receives: it
 * must receive none.
 */
class LocalOpenApiTest {
   private final AtomicInteger hits = new AtomicInteger();
   private HttpServer server;

   @TempDir
   Path directory;

   @BeforeEach
   void aServerThatCountsItsRequests() throws IOException {
      server = HttpServer.create(new InetSocketAddress("127.0.0.1", 0), 0);
      server.createContext("/", exchange -> {
         hits.incrementAndGet();
         byte[] body = "{\"type\": \"string\"}".getBytes(StandardCharsets.UTF_8);
         exchange.sendResponseHeaders(200, body.length);
         exchange.getResponseBody().write(body);
         exchange.close();
      });
      server.start();
   }

   @AfterEach
   void stop() {
      server.stop(0);
   }

   @Test
   void aRemoteReferenceIsNeverFetchedByAnyReader() {
      String remote = "http://127.0.0.1:" + server.getAddress().getPort() + "/remote.json";
      String contract = contract(remote);

      SwaggerParseResult result = LocalOpenApi.read(contract, resolvingFully());
      assertNull(result.getOpenAPI());
      assertEquals(List.of(LocalOpenApi.EXTERNAL + remote), result.getMessages());
      ContractDocument document = new ContractDocument("api.yaml", contract);
      assertThrows(ContractNotSupported.class, () -> new SwaggerContractReader().read(document));
      assertThrows(ContractNotSupported.class, () -> new SwaggerWorkflowContracts().read(document));
      assertDoesNotThrow(() -> new SwaggerContractShapes().shape(contract));
      SwaggerParseResult unresolved = LocalOpenApi.read(contract, new ParseOptions());
      assertEquals(remote, unresolved.getOpenAPI().getPaths().get("/x").getGet().getResponses().get("200").getContent()
            .get("application/json").getSchema().get$ref());
      assertEquals(0, hits.get());
   }

   @Test
   void aFileReferenceIsNeverRead() throws IOException {
      Path secret = Files.writeString(directory.resolve("local.json"), "{\"type\": \"string\"}");

      for (String reference : List.of(secret.toString(), "file://" + secret, "local.json", "../local.json#/x")) {
         SwaggerParseResult result = LocalOpenApi.read(contract(reference), resolvingFully());
         assertNull(result.getOpenAPI(), reference);
         assertEquals(List.of(LocalOpenApi.EXTERNAL + reference), result.getMessages());
      }
   }

   @Test
   void internalReferencesAreResolvedAsBefore() {
      SwaggerParseResult result = LocalOpenApi.read("""
            openapi: 3.0.3
            info: {title: t, version: '1'}
            paths:
              /x:
                get:
                  responses:
                    '200':
                      description: ok
                      content:
                        application/json:
                          schema: {$ref: '#/components/schemas/Item'}
            components:
              schemas:
                Item: {type: object, properties: {id: {type: string}}}
            """, resolvingFully());

      assertTrue(result.getOpenAPI().getPaths().get("/x").getGet().getResponses().get("200").getContent()
            .get("application/json").getSchema().getProperties().containsKey("id"));
   }

   @Test
   void aReferenceWrittenInAnExampleADefaultOrAnExtensionIsDataNotARefusal() {
      String contract = """
            openapi: 3.1.0
            info: {title: t, version: '1', x-origin: {$ref: 'http://127.0.0.1:9/origin'}}
            paths:
              /x:
                get:
                  parameters:
                    - name: q
                      in: query
                      schema: {type: object, default: {$ref: 'http://127.0.0.1:9/default'}}
                      example: {$ref: 'http://127.0.0.1:9/parameter'}
                  responses:
                    '200':
                      description: ok
                      content:
                        application/json:
                          schema:
                            type: object
                            examples: [{$ref: 'http://127.0.0.1:9/listed'}]
                            properties:
                              link: {type: object, example: {$ref: '../link.json'}}
                          examples:
                            linked:
                              value: {$ref: 'http://127.0.0.1:9/value'}
            """;

      SwaggerParseResult result = LocalOpenApi.read(contract, resolvingFully());

      assertEquals(List.of(),
            result.getMessages().stream().filter(message -> message.startsWith(LocalOpenApi.EXTERNAL)).toList());
      assertTrue(result.getOpenAPI().getPaths().containsKey("/x"));
      assertEquals(0, hits.get());
   }

   @Test
   void aSchemaNamedLikeAnExampleIsStillRead() {
      for (String named : List.of("properties: {example: {$ref: '../a.json'}}",
            "properties: {x-link: {$ref: '../a.json'}}", "properties: {default: {$ref: '../a.json'}}")) {
         String contract = """
               openapi: 3.0.3
               info: {title: t, version: '1'}
               paths: {}
               components:
                 schemas:
                   Order:
                     type: object
                     %s
               """.formatted(named);

         assertEquals(List.of(LocalOpenApi.EXTERNAL + "../a.json"),
               LocalOpenApi.read(contract, resolvingFully()).getMessages(), named);
      }
      assertEquals(Optional.of("../b.json"), LocalOpenApi.externalReference("""
            components:
              schemas:
                example: {$ref: '../b.json'}
            """));
   }

   @Test
   void theExternalReferenceNamedIsCutAndAnUnreadableTextNamesNone() {
      assertEquals(Optional.of("h".repeat(200)), LocalOpenApi.externalReference(contract("h".repeat(300))));
      assertEquals(Optional.empty(), LocalOpenApi.externalReference("[: not yaml"));
      assertEquals(Optional.empty(), LocalOpenApi.externalReference(contract("#/components/schemas/Item")));
   }

   @Test
   void aDocumentThatIsNoYamlIsRefusedBeforeSwaggerParserReadsIt() {
      assertNull(LocalOpenApi.read("[: not yaml", resolvingFully()).getOpenAPI());
   }

   private static ParseOptions resolvingFully() {
      ParseOptions options = new ParseOptions();
      options.setResolve(true);
      options.setResolveFully(true);
      return options;
   }

   private static String contract(String reference) {
      return """
            openapi: 3.0.3
            info: {title: t, version: '1'}
            paths:
              /x:
                get:
                  responses:
                    '200':
                      description: ok
                      content:
                        application/json:
                          schema:
                            $ref: '%s'
            """.formatted(reference);
   }
}
