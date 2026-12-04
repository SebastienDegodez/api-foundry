package io.github.qa.foundry.infrastructure.openapi;

import com.fasterxml.jackson.core.JacksonException;
import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import com.fasterxml.jackson.dataformat.yaml.YAMLMapper;
import io.swagger.v3.parser.OpenAPIV3Parser;
import io.swagger.v3.parser.core.models.ParseOptions;
import io.swagger.v3.parser.core.models.SwaggerParseResult;
import java.util.ArrayDeque;
import java.util.Deque;
import java.util.Iterator;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.Set;

/**
 * swagger-parser, kept inside the document it reads (§11 Isolation): a contract
 * is hostile input, and swagger-parser follows a {@code $ref} to another
 * document, fetching an {@code http://} URL (server-side request forgery) or
 * reading a file of the server ({@code /etc/…}, {@code ../…}), whenever it
 * resolves references. Before a resolving read, every {@code $ref} is read: one
 * that is not internal ({@code #/…}) refuses the whole document, with a message
 * naming it, and nothing is fetched nor read. A read that resolves nothing
 * ({@code resolve} and {@code resolveFully} off) follows no reference and keeps
 * an external one as written (the compatibility of multi-file contracts
 * compares them so). Every reader of OpenAPI text goes through {@link #read}.
 */
public final class LocalOpenApi {
   static final String EXTERNAL = "external $ref not followed: ";
   private static final String REFERENCE = "$ref";
   private static final String INTERNAL = "#";
   private static final ObjectMapper YAML = new YAMLMapper();
   private static final int LONGEST_REFERENCE = 200;
   private static final String UNREADABLE = "(unreadable document)";
   private static final String ITEM = "[]";
   private static final String EXTENSION = "x-";
   private static final String EXAMPLES = "examples";
   private static final String VALUE = "value";
   private static final Set<String> OPAQUE = Set.of("example", "default");
   private static final Set<String> NAMED_MAPS = Set.of("properties", "patternProperties", "dependentSchemas", "$defs",
         "definitions", "schemas", "responses", "parameters", "examples", "requestBodies", "headers", "securitySchemes",
         "links", "callbacks", "pathItems", "paths", "webhooks", "content", "encoding");

   private LocalOpenApi() {
   }

   /**
    * What swagger-parser reads of the text, or a refusal when a reference leaves
    * it.
    */
   public static SwaggerParseResult read(String content, ParseOptions options) {
      Optional<String> external = Optional.of(options).filter(LocalOpenApi::resolving)
            .flatMap(resolving -> external(content));
      if (external.isPresent()) {
         SwaggerParseResult refused = new SwaggerParseResult();
         refused.setMessages(List.of(EXTERNAL + external.get()));
         return refused;
      }
      return new OpenAPIV3Parser().readContents(content, null, options);
   }

   private static boolean resolving(ParseOptions options) {
      return options.isResolve() || options.isResolveFully();
   }

   /**
    * The first {@code $ref} of the contract that is not internal, if any, cut to
    * {@value #LONGEST_REFERENCE} characters; none when the text is no YAML
    * (swagger-parser then reads no contract either).
    */
   public static Optional<String> externalReference(String content) {
      return external(content).filter(reference -> !UNREADABLE.equals(reference))
            .map(reference -> reference.substring(0, Math.min(LONGEST_REFERENCE, reference.length())));
   }

   /**
    * The first {@code $ref} that is not internal; {@value #UNREADABLE} when the
    * text is no YAML. Values swagger-parser keeps as they are written, and never
    * resolves, are not read: {@code example}, {@code default}, the {@code value}
    * of a named example, a schema's {@code examples} list and {@code x-}
    * extensions, unless the key names an entry of a named map ({@code properties},
    * {@code schemas}, …), as a property {@code example} does.
    */
   static Optional<String> external(String content) {
      JsonNode root;
      try {
         root = YAML.readTree(content);
      } catch (JacksonException | RuntimeException unreadable) {
         return Optional.of(UNREADABLE);
      }
      Deque<Visit> visits = new ArrayDeque<>();
      Optional.ofNullable(root).ifPresent(node -> visits.push(new Visit(node, "", "")));
      while (!visits.isEmpty()) {
         Visit visit = visits.pop();
         Iterator<Map.Entry<String, JsonNode>> fields = visit.node().fields();
         while (fields.hasNext()) {
            Map.Entry<String, JsonNode> field = fields.next();
            if (REFERENCE.equals(field.getKey()) && !internal(field.getValue())) {
               return Optional
                     .of(field.getValue().isTextual() ? field.getValue().asText() : field.getValue().toString());
            }
            Optional.of(new Visit(field.getValue(), field.getKey(), visit.key())).filter(child -> !opaque(child, visit))
                  .ifPresent(visits::push);
         }
         if (visit.node().isArray()) {
            visit.node().elements().forEachRemaining(element -> visits.push(new Visit(element, ITEM, visit.key())));
         }
      }
      return Optional.empty();
   }

   /**
    * A value swagger-parser keeps as written: it is no entry of a named map, and
    * its key is {@code example}, {@code default}, an extension, the {@code value}
    * of a named example or a list of {@code examples}.
    */
   private static boolean opaque(Visit child, Visit parent) {
      if (NAMED_MAPS.contains(parent.key())) {
         return false;
      }
      String key = child.key();
      return OPAQUE.contains(key) || key.startsWith(EXTENSION) || EXAMPLES.equals(key) && child.node().isArray()
            || VALUE.equals(key) && EXAMPLES.equals(parent.parent());
   }

   /** A node, the key it is found at, and the key of the node holding it. */
   private record Visit(JsonNode node, String key, String parent) {
   }
   private static boolean internal(JsonNode reference) {
      return reference.isTextual() && reference.asText().startsWith(INTERNAL);
   }
}
