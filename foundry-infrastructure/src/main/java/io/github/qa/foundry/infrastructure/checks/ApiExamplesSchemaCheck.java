package io.github.qa.foundry.infrastructure.checks;

import com.fasterxml.jackson.databind.JsonNode;
import com.networknt.schema.Error;
import com.networknt.schema.InputFormat;
import com.networknt.schema.Schema;
import com.networknt.schema.SchemaRegistry;
import com.networknt.schema.SpecificationVersion;
import io.github.qa.foundry.domain.proposal.CheckFinding;
import io.github.qa.foundry.domain.proposal.CheckResult;
import io.github.qa.foundry.domain.proposal.DeliveryCheck;
import io.github.qa.foundry.domain.proposal.FindingReason;
import io.github.qa.foundry.domain.proposal.ProposedFiles;
import java.io.IOException;
import java.io.InputStream;
import java.io.UncheckedIOException;
import java.nio.charset.StandardCharsets;
import java.util.ArrayList;
import java.util.LinkedHashSet;
import java.util.List;
import java.util.Set;
import java.util.stream.Stream;
import tools.jackson.core.JacksonException;

/**
 * The APIExamples files against the v1alpha1 JSON schema of Microcks, its root
 * closed: a root property the schema does not declare is unknown (PRD glossary,
 * extra properties forbidden), as the schema closes its examples.
 */
final class ApiExamplesSchemaCheck {
   private static final String SCHEMA_RESOURCE = "schema/APIExamples-v1alpha1-schema.json";
   private static final String ADDITIONAL_PROPERTIES = "additionalProperties";

   private final Schema schema;
   private final Set<String> rootProperties;

   ApiExamplesSchemaCheck() {
      String text = resource();
      this.schema = SchemaRegistry.withDefaultDialect(SpecificationVersion.DRAFT_2020_12).getSchema(text,
            InputFormat.JSON);
      this.rootProperties = new LinkedHashSet<>(schema.getSchemaNode().path("properties").propertyNames());
   }

   /**
    * The APIExamples files against the schema; any other delivered file fails but
    * an Arazzo file, read by its own check: what no check can read does not leave
    * Foundry.
    */
   CheckResult check(ProposedFiles delivered) {
      Stream<CheckFinding> unrecognised = delivered.stream()
            .filter(file -> !ApiExamplesFile.isApiExamples(file) && !ArazzoSchemaCheck.isArazzo(file))
            .map(file -> new CheckFinding(FindingReason.UNRECOGNISED_FILE, file.path(), ""));
      return new CheckResult(DeliveryCheck.API_EXAMPLES_VALID,
            Stream.concat(ApiExamplesFile.of(delivered).stream().flatMap(this::findings), unrecognised).toList());
   }

   private Stream<CheckFinding> findings(ApiExamplesFile file) {
      if (file.tree().isEmpty()) {
         return Stream.of(new CheckFinding(FindingReason.SCHEMA_VIOLATION, file.path(),
               "/ : " + file.unreadable().orElse("not YAML")));
      }
      return Stream.concat(unknownRootProperties(file, file.tree().get()), schemaFindings(file));
   }

   private Stream<CheckFinding> unknownRootProperties(ApiExamplesFile file, JsonNode root) {
      List<String> names = new ArrayList<>();
      root.fieldNames().forEachRemaining(names::add);
      return names.stream().filter(name -> !rootProperties.contains(name))
            .map(name -> new CheckFinding(FindingReason.UNKNOWN_PROPERTY, file.path(), name));
   }

   private Stream<CheckFinding> schemaFindings(ApiExamplesFile file) {
      List<Error> errors;
      try {
         errors = new SchemaErrors(schema.validate(file.file().content(), InputFormat.YAML)).explained();
      } catch (JacksonException unreadable) {
         return Stream.of(new CheckFinding(FindingReason.SCHEMA_VIOLATION, file.path(), "/ : not YAML"));
      }
      return Stream.concat(unknownProperties(file, errors), violations(file, errors));
   }

   private static Stream<CheckFinding> unknownProperties(ApiExamplesFile file, List<Error> errors) {
      return errors.stream().filter(error -> ADDITIONAL_PROPERTIES.equals(error.getKeyword()))
            .map(error -> new CheckFinding(FindingReason.UNKNOWN_PROPERTY, file.path(), error.getProperty()));
   }

   private static Stream<CheckFinding> violations(ApiExamplesFile file, List<Error> errors) {
      return errors.stream().filter(error -> !ADDITIONAL_PROPERTIES.equals(error.getKeyword()))
            .map(error -> new CheckFinding(FindingReason.SCHEMA_VIOLATION, file.path(),
                  error.getInstanceLocation() + " : " + error.getMessage()));
   }

   private static String resource() {
      try (InputStream stream = ApiExamplesSchemaCheck.class.getClassLoader().getResourceAsStream(SCHEMA_RESOURCE)) {
         return new String(stream.readAllBytes(), StandardCharsets.UTF_8);
      } catch (IOException unreadable) {
         throw new UncheckedIOException(unreadable);
      }
   }
}
