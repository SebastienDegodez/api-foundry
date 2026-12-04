package io.github.qa.foundry.infrastructure.openapi;

import static org.junit.jupiter.api.Assertions.assertDoesNotThrow;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertNull;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import com.sun.net.httpserver.HttpServer;
import io.github.qa.foundry.application.design.port.ContractNotSupported;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.swagger.v3.core.util.Json;
import io.swagger.v3.parser.OpenAPIV3Parser;
import io.swagger.v3.parser.core.models.ParseOptions;
import io.swagger.v3.parser.core.models.SwaggerParseResult;
import java.io.IOException;
import java.io.UncheckedIOException;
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
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.ValueSource;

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
            info: {title: t, version: '1'}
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

   /**
    * The probes of the review (callback expressions named {@code default},
    * {@code example} or {@code x-…}, a discriminator mapping, refs in example data
    * and extensions, duplicate keys, aliases, escaped keys, several documents,
    * OpenAPI 3.1 identifiers): through every resolving reader, no request reaches
    * the server.
    */
   @ParameterizedTest
   @ValueSource(strings = {"A", "C", "CB-default", "CB-example", "CB-x-cb", "CB-comp", "D", "DISC", "E", "EXV", "F",
         "G", "H", "I", "B-comp", "B-hdr", "B-links", "B-misc", "B-propnames", "B-tag", "B-uni.json", "P1", "P1f",
         "P1u", "P1r", "P2", "P3"})
   void noHostileContractReachesTheServerThroughAnyResolvingReader(String probe) {
      String contract = probe(probe);
      ContractDocument document = new ContractDocument("api.yaml", contract);

      LocalOpenApi.read(contract, resolvingFully());
      quietly(() -> new SwaggerContractReader().read(document));
      quietly(() -> new SwaggerWorkflowContracts().read(document));

      assertEquals(0, hits.get(), probe);
   }

   @ParameterizedTest
   @ValueSource(strings = {"A", "C", "CB-default", "CB-example", "CB-x-cb", "CB-comp", "D", "DISC", "EXV", "G", "H",
         "I", "B-comp", "B-hdr", "B-links", "B-misc", "B-propnames", "B-tag", "B-uni.json", "P1", "P1f", "P1u", "P1r",
         "P2", "P3"})
   void theScanRefusesEveryProbeThatLeavesTheDocument(String probe) {
      SwaggerParseResult result = LocalOpenApi.read(probe(probe), resolvingFully());

      assertNull(result.getOpenAPI(), probe);
      assertEquals(1, result.getMessages().size(), probe);
      assertTrue(result.getMessages().getFirst().startsWith(LocalOpenApi.EXTERNAL), result.getMessages().toString());
   }

   /**
    * The second barrier alone: with the scan bypassed, swagger-parser and the
    * resolution of the references still fetch nothing and read no file.
    */
   @ParameterizedTest
   @ValueSource(strings = {"A", "C", "CB-default", "CB-example", "CB-x-cb", "CB-comp", "D", "DISC", "E", "EXV", "F",
         "G", "H", "I", "B-comp", "B-hdr", "B-links", "B-misc", "B-propnames", "B-tag", "B-uni.json", "P1", "P1f",
         "P1u", "P1r", "P2", "P3"})
   void withoutTheScanSwaggerParserStillFetchesNothing(String probe) {
      quietly(() -> LocalOpenApi.parse(probe(probe), resolvingFully()));
      quietly(() -> LocalOpenApi.parse(probe(probe), resolvingEverything()));

      assertEquals(0, hits.get(), probe);
   }

   @Test
   void withoutTheScanSwaggerParserReadsNoFile() throws IOException {
      Path secret = Files.writeString(directory.resolve("secret.yaml"),
            "openapi: 3.0.3\ninfo: {title: t, version: '1'}\npaths: {}\n"
                  + "components: {schemas: {Secret: {type: object, properties: {leaked: {type: string}}}}}\n");

      for (String reference : List.of(secret + "#/components/schemas/Secret",
            "file://" + secret + "#/components/schemas/Secret")) {
         for (String version : List.of("3.0.3", "3.1.0")) {
            String contract = contract(reference).replace("openapi: 3.0.3", "openapi: " + version);
            for (ParseOptions options : List.of(resolvingFully(), resolvingEverything())) {
               SwaggerParseResult result = LocalOpenApi.parse(contract, options);

               assertTrue(
                     Optional.ofNullable(result.getOpenAPI())
                           .map(api -> api.getPaths().get("/x").getGet().getResponses().get("200").getContent()
                                 .get("application/json").getSchema())
                           .map(schema -> schema.getProperties() == null
                                 || !schema.getProperties().containsKey("leaked"))
                           .orElse(true),
                     reference + " " + version);
            }
         }
      }
   }

   /**
    * An identifier that would move the base of an internal reference to a file of
    * the server reads nothing either.
    */
   @Test
   void withoutTheScanAnIdentifierLeadsNoReferenceOut() throws IOException {
      Path secret = Files.writeString(directory.resolve("base.json"),
            "{\"components\": {\"schemas\": {\"Item\": {\"type\": \"object\", \"properties\": {\"leaked\": {}}}}}}");
      String contract = """
            openapi: 3.1.0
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
                            $id: '%s'
                            properties:
                              item: {$ref: '#/components/schemas/Item'}
                              other: {$dynamicRef: '%s#/components/schemas/Item'}
            components:
              schemas:
                Item: {type: object, properties: {own: {type: string}}}
            """.formatted(secret.toUri(), secret.toUri());

      SwaggerParseResult result = LocalOpenApi.parse(contract, resolvingEverything());

      assertTrue(result.getOpenAPI().toString().contains("own"), result.getMessages().toString());
      assertTrue(!result.getOpenAPI().toString().contains("leaked"), result.getOpenAPI().toString());
   }

   /**
    * A legitimate contract reads as swagger-parser reads its text: aliases and
    * merge keys expanded, properties named {@code $id} or {@code operationRef},
    * required fields and example data as written.
    */
   @ParameterizedTest
   @ValueSource(strings = {"L-alias", "L-merge", "L-props"})
   void aLegitimateContractReadsAsSwaggerParserReadsIt(String name) {
      String contract = resource("/openapi/legitimate/" + name + ".yaml");

      for (ParseOptions options : List.of(resolvingFully(), resolvingEverything())) {
         assertEquals(Json.pretty(new OpenAPIV3Parser().readContents(contract, null, options).getOpenAPI()),
               Json.pretty(LocalOpenApi.read(contract, options).getOpenAPI()), name);
      }
      assertEquals(Optional.empty(), LocalOpenApi.externalReference(contract));
   }

   /**
    * A property named {@code example}, {@code default} or {@code value} is a name,
    * not example data: with the scan bypassed, the rewrite alone points its
    * reference inside the document, and the scan refuses it too.
    */
   @ParameterizedTest
   @ValueSource(strings = {"P1", "P1f", "P1u", "P1r", "P2", "P3"})
   void aPropertyNamedLikeExampleDataIsKeptInsideByEachBarrier(String name) {
      String contract = probe(name);

      String kept = LocalOpenApi.kept(contract).orElseThrow();

      assertTrue(kept.contains(LocalOpenApi.NOT_FOLLOWED), kept);
      assertEquals(List.of(), kept.lines().flatMap(line -> List.of(line.split("\"\\$ref\":\"")).stream().skip(1))
            .filter(reference -> !reference.startsWith("#")).toList(), kept);
      assertTrue(LocalOpenApi.externalReference(contract).isPresent(), name);
   }

   @Test
   void aDiscriminatorMapsOnlyInsideTheDocument() {
      for (String mapping : List.of("'#/components/schemas/X'", "X")) {
         assertEquals(Optional.empty(), LocalOpenApi.externalReference(discriminated(mapping)), mapping);
      }
      for (String mapping : List.of("'../x.json'", "'x.yaml'", "'http://127.0.0.1:9/x'", "'/etc/x'")) {
         assertTrue(LocalOpenApi.externalReference(discriminated(mapping)).isPresent(), mapping);
      }
   }

   @Test
   void underCallbacksNothingIsExampleData() {
      for (String expression : List.of("default", "example", "examples", "x-cb", "value")) {
         String contract = """
               callbacks:
                 cb:
                   %s:
                     post: {requestBody: {content: {application/json: {schema: {$ref: '../c.json'}}}}}
               """.formatted(expression);

         assertEquals(Optional.of("../c.json"), LocalOpenApi.externalReference(contract), expression);
      }
      assertEquals(Optional.of("../e.json"), LocalOpenApi.externalReference("info: {x-e: {$ref: '../e.json'}}"));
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

   private String server() {
      return "http://127.0.0.1:" + server.getAddress().getPort();
   }

   private String probe(String name) {
      return resource("/openapi/hostile/" + (name.contains(".") ? name : name + ".yaml")).replace("${server}", server())
            .replace("${file}", directory.resolve("leak.json").toString());
   }

   private static String resource(String name) {
      try (var stream = LocalOpenApiTest.class.getResourceAsStream(name)) {
         return new String(stream.readAllBytes(), StandardCharsets.UTF_8);
      } catch (IOException unreadable) {
         throw new UncheckedIOException(unreadable);
      }
   }

   private static void quietly(Runnable reading) {
      try {
         reading.run();
      } catch (RuntimeException refused) {
         // a refusal is fine: only a request or a file read would not be
      }
   }

   private static String discriminated(String mapping) {
      return """
            components:
              schemas:
                X: {type: object}
                Y:
                  oneOf: [{$ref: '#/components/schemas/X'}]
                  discriminator: {propertyName: k, mapping: {x: %s}}
            """.formatted(mapping);
   }

   private static ParseOptions resolvingEverything() {
      ParseOptions options = resolvingFully();
      options.setResolveCombinators(true);
      options.setFlatten(true);
      options.setValidateExternalRefs(true);
      return options;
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
