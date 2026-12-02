package io.github.qa.foundry.app.examples;

import com.networknt.schema.Error;
import com.networknt.schema.InputFormat;
import com.networknt.schema.Schema;
import com.networknt.schema.SchemaRegistry;
import com.networknt.schema.SpecificationVersion;
import java.io.ByteArrayInputStream;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.nio.charset.StandardCharsets;
import java.util.ArrayList;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Locale;
import java.util.Map;
import java.util.zip.ZipEntry;
import java.util.zip.ZipInputStream;
import tools.jackson.databind.JsonNode;
import tools.jackson.databind.json.JsonMapper;
import tools.jackson.databind.node.ObjectNode;
import tools.jackson.dataformat.yaml.YAMLMapper;

/**
 * Oracles of the integration tests: schema checks of an APIExamples file, ZIP
 * reading and a readable line diff.
 */
final class ExamplesFiles {
   private static final YAMLMapper YAML = new YAMLMapper();
   private static final JsonMapper JSON = new JsonMapper();
   private static final SchemaRegistry SCHEMAS = SchemaRegistry.withDefaultDialect(SpecificationVersion.DRAFT_2020_12);

   private ExamplesFiles() {
   }

   /**
    * Errors of an APIExamples file against the APIExamples v1alpha1 JSON schema of
    * Microcks.
    */
   static List<Error> v1alpha1Errors(String examplesFile) {
      Schema schema = SCHEMAS.getSchema(ReferenceDatasets.text(ReferenceDatasets.API_EXAMPLES_SCHEMA),
            InputFormat.JSON);
      return schema.validate(examplesFile, InputFormat.YAML);
   }

   /** Operation keys of an APIExamples file, in file order. */
   static List<String> operationKeys(String examplesFile) {
      return new ArrayList<>(YAML.readTree(examplesFile).path("operations").propertyNames());
   }

   /**
    * For every example of an APIExamples file, the errors of its response body
    * against the response schema its operation declares in the OpenAPI contract,
    * keyed {@code VERB /path example}. An example whose response declares no
    * content has no body to check and is left out.
    */
   static Map<String, List<Error>> responseSchemaErrors(String examplesFile, String openApiContract) {
      Map<String, List<Error>> errors = new LinkedHashMap<>();
      for (Map.Entry<String, JsonNode> operation : YAML.readTree(examplesFile).path("operations").properties()) {
         for (Map.Entry<String, JsonNode> example : operation.getValue().properties()) {
            JsonNode response = example.getValue().path("response");
            if (!response.has("mediaType")) {
               continue;
            }
            JsonNode body = response.path("body");
            errors.put(operation.getKey() + " " + example.getKey(),
                  responseSchemaErrors(openApiContract, operation.getKey(), response.path("status").asString(),
                        response.path("mediaType").asString(), body.isString() ? body.asString() : body.toString()));
         }
      }
      return errors;
   }

   /**
    * The errors of one response body (JSON text) against the response schema the
    * OpenAPI contract declares for an operation ({@code VERB /path}), a status and
    * a media type.
    */
   static List<Error> responseSchemaErrors(String openApiContract, String operation, String status, String mediaType,
         String body) {
      JsonNode contract = YAML.readTree(openApiContract);
      String[] verbAndPath = operation.split(" ", 2);
      JsonNode declared = resolved(contract, contract.path("paths").path(verbAndPath[1])
            .path(verbAndPath[0].toLowerCase(Locale.ROOT)).path("responses").path(status));
      JsonNode schemaNode = declared.path("content").path(mediaType).path("schema");
      if (schemaNode.isMissingNode()) {
         throw new AssertionError(
               "no " + mediaType + " response schema in the contract for " + operation + " status " + status);
      }
      ObjectNode rootedSchema = (ObjectNode) schemaNode.deepCopy();
      rootedSchema.set("components", contract.path("components"));
      return SCHEMAS.getSchema(rootedSchema).validate(JSON.readTree(body));
   }

   /**
    * The node a local {@code $ref} ({@code #/components/responses/QuotaExceeded})
    * points to, or the node itself when it is no reference.
    */
   private static JsonNode resolved(JsonNode contract, JsonNode node) {
      String reference = node.path("$ref").asString("");
      return reference.startsWith("#/") ? contract.at(reference.substring(1)) : node;
   }

   /** Entries of a ZIP archive and their content as text, in archive order. */
   static Map<String, String> zipEntries(byte[] archive) {
      Map<String, String> entries = new LinkedHashMap<>();
      try (ZipInputStream zip = new ZipInputStream(new ByteArrayInputStream(archive))) {
         for (ZipEntry entry = zip.getNextEntry(); entry != null; entry = zip.getNextEntry()) {
            entries.put(entry.getName(), new String(zip.readAllBytes(), StandardCharsets.UTF_8));
         }
      } catch (IOException e) {
         throw new UncheckedIOException(e);
      }
      return entries;
   }

   /**
    * A line diff (longest common subsequence) of an actual file against the
    * expected one, empty when equal.
    */
   static String diff(String expected, String actual) {
      List<String> wanted = expected.lines().toList();
      List<String> got = actual.lines().toList();
      int[][] common = new int[wanted.size() + 1][got.size() + 1];
      for (int i = wanted.size() - 1; i >= 0; i--) {
         for (int j = got.size() - 1; j >= 0; j--) {
            common[i][j] = wanted.get(i).equals(got.get(j))
                  ? common[i + 1][j + 1] + 1
                  : Math.max(common[i + 1][j], common[i][j + 1]);
         }
      }
      StringBuilder diff = new StringBuilder();
      int i = 0;
      int j = 0;
      while (i < wanted.size() || j < got.size()) {
         if (i < wanted.size() && j < got.size() && wanted.get(i).equals(got.get(j))) {
            i++;
            j++;
         } else if (j < got.size() && (i == wanted.size() || common[i][j + 1] >= common[i + 1][j])) {
            diff.append("+ ").append(j + 1).append(": ").append(got.get(j++)).append('\n');
         } else {
            diff.append("- ").append(i + 1).append(": ").append(wanted.get(i++)).append('\n');
         }
      }
      return diff.toString();
   }
}
