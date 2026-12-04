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
    * The first {@code $ref} that is not internal; the text itself when it is no
    * YAML.
    */
   static Optional<String> external(String content) {
      JsonNode root;
      try {
         root = YAML.readTree(content);
      } catch (JacksonException | RuntimeException unreadable) {
         return Optional.of("(unreadable document)");
      }
      Deque<JsonNode> nodes = new ArrayDeque<>();
      Optional.ofNullable(root).ifPresent(nodes::push);
      while (!nodes.isEmpty()) {
         JsonNode node = nodes.pop();
         Iterator<Map.Entry<String, JsonNode>> fields = node.fields();
         while (fields.hasNext()) {
            Map.Entry<String, JsonNode> field = fields.next();
            if (REFERENCE.equals(field.getKey()) && !internal(field.getValue())) {
               return Optional
                     .of(field.getValue().isTextual() ? field.getValue().asText() : field.getValue().toString());
            }
            nodes.push(field.getValue());
         }
         if (node.isArray()) {
            node.elements().forEachRemaining(nodes::push);
         }
      }
      return Optional.empty();
   }

   private static boolean internal(JsonNode reference) {
      return reference.isTextual() && reference.asText().startsWith(INTERNAL);
   }
}
