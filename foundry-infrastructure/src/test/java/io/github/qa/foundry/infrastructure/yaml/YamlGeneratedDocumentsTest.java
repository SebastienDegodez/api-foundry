package io.github.qa.foundry.infrastructure.yaml;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertNull;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.domain.design.CallTarget;
import io.github.qa.foundry.domain.design.DecidedPattern;
import io.github.qa.foundry.domain.design.DocumentMapping;
import io.github.qa.foundry.domain.design.DocumentNode;
import io.github.qa.foundry.domain.design.DocumentText;
import io.github.qa.foundry.domain.design.HiddenParameters;
import io.github.qa.foundry.domain.design.MediaType;
import io.github.qa.foundry.domain.design.NamingOrigin;
import io.github.qa.foundry.domain.design.NamingSource;
import io.github.qa.foundry.domain.design.ObservedBody;
import io.github.qa.foundry.domain.design.ObservedCall;
import io.github.qa.foundry.domain.design.ObservedInput;
import io.github.qa.foundry.domain.design.ObservedRequest;
import io.github.qa.foundry.domain.design.ObservedResponse;
import io.github.qa.foundry.domain.design.PathPattern;
import io.github.qa.foundry.domain.design.PatternStatus;
import io.github.qa.foundry.domain.design.PatternedCall;
import io.github.qa.foundry.domain.design.TrafficConsolidation;
import io.swagger.v3.oas.models.OpenAPI;
import io.swagger.v3.oas.models.media.Schema;
import io.swagger.v3.parser.OpenAPIV3Parser;
import io.swagger.v3.parser.core.models.ParseOptions;
import io.swagger.v3.parser.core.models.SwaggerParseResult;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.SequencedMap;
import java.util.Set;
import java.util.stream.IntStream;
import java.util.stream.Stream;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.ValueSource;

/**
 * An OpenAPI consolidated from traffic, written as YAML, is read by
 * swagger-parser as the checks of E1.10 read it, OpenAPI 3.1 types with
 * {@code null} and the type conflict extension included; a text that reads as a
 * number or a boolean stays a text.
 */
class YamlGeneratedDocumentsTest {
   private static final NamingOrigin PERSON = new NamingOrigin(NamingSource.PERSON, "karim");
   private static final MediaType JSON = new MediaType("application/json");

   private final YamlGeneratedDocuments writer = new YamlGeneratedDocuments();

   @Test
   void writesTheDocumentAsYamlInItsOrder() {
      String document = writer.write(new TrafficConsolidation("orders-svc", new HiddenParameters(Set.of("api_key")))
            .consolidate(List.of(call("GET", "/orders/{orderId}", "/orders/O-1", "api_key=k&page=2", null, "200",
                  "{\"id\":\"O-1\",\"note\":null}")))
            .document());

      assertEquals("""
            openapi: 3.1.0
            info:
              title: orders-svc
              version: 0.1.0
              description: "Consolidated by Foundry from observed traffic (schema.inference v1, path.naming v2)."
            paths:
              "/orders/{orderId}":
                get:
                  parameters:
                  - name: orderId
                    in: path
                    required: true
                    schema:
                      type: string
                  - name: page
                    in: query
                    required: true
                    schema:
                      type: string
                  responses:
                    "200":
                      description: "Observed response"
                      content:
                        "application/json":
                          schema:
                            type: object
                            properties:
                              id:
                                type: string
                              note:
                                type: "null"
                            required:
                            - id
                            - note
            """, document);
   }

   @Test
   void swaggerParserReadsTheTypesWithNullAndTheConflict() {
      List<PatternedCall> calls = IntStream.range(0, 40)
            .mapToObj(
                  index -> call("POST", "/orders", "/orders", "",
                        "{\"quantity\":" + (index < 38 ? "2" : "\"two\"") + ",\"coupon\":"
                              + (index < 5 ? "null" : "\"C\"") + ",\"lines\":[{\"sku\":\"S\"}]}",
                        "201", "{\"id\":\"O\"}"))
            .toList();
      String document = writer.write(
            new TrafficConsolidation("orders-svc", new HiddenParameters(Set.of())).consolidate(calls).document());

      OpenAPI api = read(document);
      Schema<?> request = api.getPaths().get("/orders").getPost().getRequestBody().getContent().get("application/json")
            .getSchema();
      Schema<?> quantity = (Schema<?>) request.getProperties().get("quantity");
      assertNull(quantity.getTypes(), document);
      assertEquals(List.of(Map.of("type", "integer", "count", 38), Map.of("type", "string", "count", 2)),
            quantity.getExtensions().get("x-foundry-type-conflict"));
      assertEquals(Set.of("string", "null"), ((Schema<?>) request.getProperties().get("coupon")).getTypes());
      assertEquals(Set.of("string"),
            ((Schema<?>) ((Schema<?>) request.getProperties().get("lines")).getItems().getProperties().get("sku"))
                  .getTypes());
      assertEquals(Set.of("201"), api.getPaths().get("/orders").getPost().getResponses().keySet());
   }

   @Test
   void aTextThatReadsAsAnotherTypeStaysAText() {
      String document = writer.write(new TrafficConsolidation("true", new HiddenParameters(Set.of()))
            .consolidate(List.of(call("GET", "/1.5", "/1.5", "", null, "204", null))).document());

      OpenAPI api = read(document);
      assertEquals("true", api.getInfo().getTitle());
      assertEquals(Set.of("/1.5"), api.getPaths().keySet());
      assertFalse(document.contains("---"), document);
   }

   @ParameterizedTest
   @ValueSource(strings = {"<<", "2024-01-01", "1_000", "&a", "*a", "!!str", "a: b", "x #y", "line\nbreak", "yes", "no",
         "on", "off", "null", "true", "False", "~", "", " lead", "- item", "? q", "%x", "@at", "`tick`", "'single'",
         "\"double\"", "{a}", "[a]", "a,b", "0x1F", ".5", "12", "1.5", "1..2.3", "1.2.", "1.2.x"})
   void aNameOrATextThatIsNotPlainSafeIsQuotedAndReadBackAsWritten(String text) {
      SequencedMap<String, DocumentNode> property = new LinkedHashMap<>();
      property.put(text, mapping("type", new DocumentText("string")));
      DocumentMapping schema = mapping("type", new DocumentText("object"), "properties", new DocumentMapping(property));
      DocumentMapping response = mapping("description", new DocumentText(text), "content",
            mapping("application/json", mapping("schema", schema)));
      SequencedMap<String, DocumentNode> document = new LinkedHashMap<>();
      document.put("openapi", new DocumentText("3.1.0"));
      document.put("info", mapping("title", new DocumentText(text), "version", new DocumentText("1.0")));
      document.put("paths", mapping("/x", mapping("get", mapping("responses", mapping("200", response)))));

      String written = writer.write(new DocumentMapping(document));

      OpenAPI api = read(written);
      assertEquals(text, api.getInfo().getTitle(), written);
      io.swagger.v3.oas.models.responses.ApiResponse observed = api.getPaths().get("/x").getGet().getResponses()
            .get("200");
      assertEquals(text, observed.getDescription(), written);
      assertEquals(Set.of(text), observed.getContent().get("application/json").getSchema().getProperties().keySet(),
            written);
   }

   @ParameterizedTest
   @ValueSource(strings = {"type", "orderId", "_x", "a.b-c_d", "Observed", "3.1.0", "0.1.0.7"})
   void aPlainSafeTextIsWrittenPlain(String text) {
      assertTrue(PlainSafeQuoting.plain(text));
      assertEquals(text + ": " + text + "\n", writer.write(mapping(text, new DocumentText(text))));
   }

   private static DocumentMapping mapping(String key, DocumentNode value) {
      SequencedMap<String, DocumentNode> entries = new LinkedHashMap<>();
      entries.put(key, value);
      return new DocumentMapping(entries);
   }

   private static DocumentMapping mapping(String key, DocumentNode value, String secondKey, DocumentNode second) {
      SequencedMap<String, DocumentNode> entries = new LinkedHashMap<>();
      entries.put(key, value);
      entries.put(secondKey, second);
      return new DocumentMapping(entries);
   }

   private static PatternedCall call(String method, String pattern, String path, String query, String request,
         String status, String response) {
      return new PatternedCall(new DecidedPattern(PathPattern.parse(pattern, PERSON), PatternStatus.CONFIRMED),
            new ObservedCall(new ObservedRequest(new CallTarget(method, path), new ObservedInput(query, body(request))),
                  new ObservedResponse(status, body(response))));
   }

   private static Optional<ObservedBody> body(String content) {
      return Stream.ofNullable(content).map(text -> new ObservedBody(text, JSON)).findFirst();
   }

   private static OpenAPI read(String document) {
      ParseOptions options = new ParseOptions();
      options.setResolve(false);
      SwaggerParseResult result = new OpenAPIV3Parser().readContents(document, null, options);
      assertEquals(List.of(), result.getMessages(), document);
      return result.getOpenAPI();
   }
}
