package io.github.qa.foundry.infrastructure.openapi;

import com.fasterxml.jackson.core.StreamReadFeature;
import com.fasterxml.jackson.core.JsonProcessingException;
import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.MappingIterator;
import com.fasterxml.jackson.databind.ObjectMapper;
import com.fasterxml.jackson.databind.node.ObjectNode;
import com.fasterxml.jackson.dataformat.yaml.YAMLMapper;
import io.swagger.v3.parser.OpenAPIV3Parser;
import io.swagger.v3.parser.core.models.ParseOptions;
import io.swagger.v3.parser.core.models.SwaggerParseResult;
import io.swagger.v3.parser.util.DeserializationUtils;
import java.io.IOException;
import java.util.ArrayDeque;
import java.util.ArrayList;
import java.util.Deque;
import java.util.Iterator;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.Set;
import java.util.regex.Pattern;

/**
 * swagger-parser, kept inside the document it reads (§11 Isolation). A contract
 * is hostile input, and swagger-parser, when it resolves references, follows a
 * {@code $ref} (or a {@code discriminator.mapping} value) to another document:
 * it fetches an {@code http://} URL (server-side request forgery) or reads a
 * file of the server ({@code /etc/…}, {@code ../…}). Two barriers, each enough
 * on its own:
 * <ol>
 * <li>swagger-parser never meets a reference that leaves the document: a
 * resolving read gives it the document as JSON, every such reference pointing
 * inside instead and every {@code $id} taken out, with every URL checked and
 * every host denied. No reader can fetch nor read a file, whatever the text
 * holds.</li>
 * <li>Before a resolving read, the text is scanned: a {@code $ref} or a
 * discriminator mapping that leaves the document refuses it, with a message
 * naming the reference. The scan is fail-closed: it reads everything but the
 * example data of a schema, media type, parameter or header ({@code example},
 * {@code default}, a schema's {@code examples} list, the {@code value} of a
 * named example), and nothing under {@code callbacks} is example data.</li>
 * </ol>
 * A read that resolves nothing keeps an external reference as written (the
 * compatibility of multi-file contracts compares them so). Every reader of
 * OpenAPI text goes through {@link #read}.
 */
public final class LocalOpenApi {
   static final String EXTERNAL = "external $ref not followed: ";
   static final String NOT_FOLLOWED = "#/x-foundry-reference-not-followed";
   private static final int LONGEST_REFERENCE = 200;
   private static final String REFERENCE = "$ref";
   private static final String INTERNAL = "#";
   private static final String UNREADABLE = "(unreadable document)";
   private static final String ITEM = "[]";
   private static final String EXAMPLES = "examples";
   private static final String VALUE = "value";
   private static final String CALLBACKS = "callbacks";
   private static final String MAPPING = "mapping";
   private static final String DISCRIMINATOR = "discriminator";
   /** A schema's name a discriminator maps to: no path, no scheme, no file. */
   private static final Pattern SCHEMA_NAME = Pattern.compile("[^/:.\\\\]+");
   private static final List<String> EVERY_HOST = List.of("*");
   private static final String IDENTIFIER = "$id";
   private static final List<String> SCHEMA_REFERENCES = List.of(REFERENCE, "$dynamicRef", "$recursiveRef");
   private static final String OPERATION_REFERENCE = "operationRef";
   private static final String EXTERNAL_VALUE = "externalValue";
   private static final String LINKS = "links";
   private static final ObjectMapper JSON = new ObjectMapper();
   private static final ObjectMapper YAML = YAMLMapper.builder().enable(StreamReadFeature.STRICT_DUPLICATE_DETECTION)
         .build();
   private static final Set<String> EXAMPLE_DATA = Set.of("example", "default");
   /** Keys whose value is a schema. */
   private static final Set<String> SCHEMA_KEYS = Set.of("schema", "items", "additionalProperties", "not", "contains",
         "propertyNames", "if", "then", "else", "unevaluatedItems", "unevaluatedProperties");
   /** Maps whose entries are schemas. */
   private static final Set<String> SCHEMA_MAPS = Set.of("properties", "patternProperties", "dependentSchemas", "$defs",
         "definitions", "schemas");
   /** Lists whose items are schemas. */
   private static final Set<String> SCHEMA_LISTS = Set.of("allOf", "oneOf", "anyOf", "prefixItems");
   /** Maps whose keys are names, not keywords. */
   private static final Set<String> NAMED_MAPS = Set.of("properties", "patternProperties", "dependentSchemas", "$defs",
         "definitions", "schemas", "content", "parameters", "headers", "examples", "responses", "paths", "callbacks",
         "links", "encoding", "requestBodies", "securitySchemes", "pathItems", "webhooks", "variables", "scopes",
         "mapping");
   /** Maps (or lists) whose entries are media types, parameters or headers. */
   private static final Set<String> HOLDERS_OF_EXAMPLES = Set.of("content", "parameters", "headers");

   private LocalOpenApi() {
   }

   /**
    * What swagger-parser reads of the text, its internal references resolved when
    * the options ask for it; a refusal when a reference leaves the text.
    */
   public static SwaggerParseResult read(String content, ParseOptions options) {
      boolean resolving = options.isResolve() || options.isResolveFully();
      Optional<String> external = Optional.of(content).filter(text -> resolving).flatMap(LocalOpenApi::external);
      if (external.isPresent()) {
         SwaggerParseResult refused = new SwaggerParseResult();
         refused.setMessages(List.of(EXTERNAL + external.get()));
         return refused;
      }
      return parse(content, options);
   }

   /**
    * The second barrier alone, without the scan. A read that resolves nothing is
    * swagger-parser's own, which follows nothing. A resolving read gives
    * swagger-parser its own tree of the text, as JSON, in which every reference
    * that leaves it points to {@value #NOT_FOLLOWED} instead and every schema
    * {@code $id} is taken out (no base can lead a reference out), with every URL
    * it could still meet checked and every host denied: it can neither fetch nor
    * read a file, and reads a legitimate contract as it would read the text.
    */
   static SwaggerParseResult parse(String content, ParseOptions options) {
      if (!options.isResolve() && !options.isResolveFully()) {
         return new OpenAPIV3Parser().readContents(content, null, guarded(options));
      }
      Optional<JsonNode> document = swaggerTree(content);
      if (document.isEmpty()) {
         return SwaggerParseResult.ofError(EXTERNAL + UNREADABLE);
      }
      try {
         return new OpenAPIV3Parser().readContents(JSON.writeValueAsString(kept(document.get())), null,
               guarded(options));
      } catch (JsonProcessingException unwritable) {
         return SwaggerParseResult.ofError(EXTERNAL + UNREADABLE);
      }
   }

   /**
    * The text as the second barrier hands it to swagger-parser, as JSON; none when
    * it is unreadable.
    */
   static Optional<String> kept(String content) {
      return swaggerTree(content).map(LocalOpenApi::kept).map(JsonNode::toString);
   }

   /** The options as given, every URL checked and every host denied. */
   private static ParseOptions guarded(ParseOptions options) {
      ParseOptions guarded = new ParseOptions();
      guarded.setResolve(options.isResolve());
      guarded.setResolveFully(options.isResolveFully());
      guarded.setResolveCombinators(options.isResolveCombinators());
      guarded.setFlatten(options.isFlatten());
      guarded.setValidateExternalRefs(options.isValidateExternalRefs());
      guarded.setSafelyResolveURL(true);
      guarded.setRemoteRefAllowList(List.of());
      guarded.setRemoteRefBlockList(EVERY_HOST);
      return guarded;
   }

   /**
    * The document kept inside itself, each node read where swagger-parser reads a
    * reference (example data aside, which it never resolves): a textual
    * {@code $ref}, {@code $dynamicRef} or {@code $recursiveRef}, the
    * {@code operationRef} of a link, the {@code externalValue} of a named example
    * and a discriminator mapping that leave it point to {@value #NOT_FOLLOWED};
    * the {@code $id} of a schema is taken out. Names of properties, required
    * fields and example data stay as written.
    */
   private static JsonNode kept(JsonNode document) {
      Deque<Visit> visits = new ArrayDeque<>();
      visits.push(Visit.root(document));
      while (!visits.isEmpty()) {
         Visit visit = visits.pop();
         if (visit.node() instanceof ObjectNode object) {
            keptInside(visit, object);
         }
         Iterator<Map.Entry<String, JsonNode>> fields = visit.node().fields();
         while (fields.hasNext()) {
            Map.Entry<String, JsonNode> field = fields.next();
            Optional.of(visit.child(field.getValue(), field.getKey())).filter(child -> !exampleData(child))
                  .ifPresent(visits::push);
         }
         if (visit.node().isArray()) {
            visit.node().elements().forEachRemaining(element -> visits.push(visit.child(element, ITEM)));
         }
      }
      return document;
   }

   /** The references of one object that leave the document, pointed inside. */
   private static void keptInside(Visit visit, ObjectNode object) {
      if (schema(visit)) {
         object.remove(IDENTIFIER);
      }
      List<String> references = new ArrayList<>(SCHEMA_REFERENCES);
      Optional.of(OPERATION_REFERENCE).filter(name -> visit.entry() && visit.key(1).equals(LINKS))
            .ifPresent(references::add);
      Optional.of(EXTERNAL_VALUE).filter(name -> visit.entry() && visit.key(1).equals(EXAMPLES))
            .ifPresent(references::add);
      references.stream().filter(name -> object.path(name).isTextual() && !internal(object.get(name)))
            .forEach(name -> object.put(name, NOT_FOLLOWED));
      List<String> mapped = new ArrayList<>();
      object.fieldNames().forEachRemaining(mapped::add);
      mapped.stream().filter(name -> visit.under(DISCRIMINATOR, MAPPING))
            .filter(name -> !mappedInside(object.get(name))).forEach(name -> object.put(name, NOT_FOLLOWED));
   }

   /** The node is a schema: the value of a schema keyword or an entry of one. */
   private static boolean schema(Visit visit) {
      String key = visit.key(0);
      String holder = visit.key(1);
      return !visit.entry() && SCHEMA_KEYS.contains(key) || visit.entry() && SCHEMA_MAPS.contains(holder)
            || ITEM.equals(key) && SCHEMA_LISTS.contains(holder);
   }

   /**
    * The tree swagger-parser builds of the text (its YAML loader, aliases and
    * merge keys expanded within its limits); none when it is unreadable.
    */
   private static Optional<JsonNode> swaggerTree(String content) {
      try {
         return Optional.ofNullable(
               DeserializationUtils.deserializeIntoTree(content, null, new ParseOptions(), new SwaggerParseResult()))
               .filter(tree -> !tree.isMissingNode());
      } catch (RuntimeException unreadable) {
         return Optional.empty();
      }
   }

   /**
    * The YAML document of the text, read strictly; none when it is unreadable,
    * holds a key twice or several documents.
    */
   private static Optional<JsonNode> document(String content) {
      try (MappingIterator<JsonNode> documents = YAML.readerFor(JsonNode.class).readValues(content)) {
         JsonNode root = documents.hasNextValue() ? documents.nextValue() : null;
         return Optional.ofNullable(root).filter(single -> !hasNext(documents));
      } catch (IOException | RuntimeException unreadable) {
         return Optional.empty();
      }
   }

   private static boolean hasNext(MappingIterator<JsonNode> documents) {
      try {
         return documents.hasNextValue();
      } catch (IOException unreadable) {
         return true;
      }
   }

   /** A discriminator maps to a schema of the document: by pointer or by name. */
   private static boolean mappedInside(JsonNode value) {
      return value.isTextual()
            && (value.asText().startsWith(INTERNAL) || SCHEMA_NAME.matcher(value.asText()).matches());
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
    * The first reference that leaves the text ({@code $ref} or discriminator
    * mapping), read in the tree swagger-parser builds; {@value #UNREADABLE} when
    * the text is no YAML, holds a key twice or several documents.
    */
   static Optional<String> external(String content) {
      Optional<JsonNode> root = document(content).flatMap(strict -> swaggerTree(content));
      if (root.isEmpty()) {
         return Optional.of(UNREADABLE);
      }
      Deque<Visit> visits = new ArrayDeque<>();
      visits.push(Visit.root(root.get()));
      while (!visits.isEmpty()) {
         Visit visit = visits.pop();
         Optional<String> leaving = leaving(visit);
         if (leaving.isPresent()) {
            return leaving;
         }
         Iterator<Map.Entry<String, JsonNode>> fields = visit.node().fields();
         while (fields.hasNext()) {
            Map.Entry<String, JsonNode> field = fields.next();
            Optional.of(visit.child(field.getValue(), field.getKey())).filter(child -> !exampleData(child))
                  .ifPresent(visits::push);
         }
         if (visit.node().isArray()) {
            visit.node().elements().forEachRemaining(element -> visits.push(visit.child(element, ITEM)));
         }
      }
      return Optional.empty();
   }

   /**
    * The reference of this node that leaves the text: its {@code $ref} not
    * internal, or a value of a discriminator mapping neither internal nor a
    * schema's name.
    */
   private static Optional<String> leaving(Visit visit) {
      JsonNode reference = visit.node().get(REFERENCE);
      if (reference != null && !internal(reference)) {
         return Optional.of(reference.isTextual() ? reference.asText() : reference.toString());
      }
      if (!visit.under(DISCRIMINATOR, MAPPING)) {
         return Optional.empty();
      }
      List<String> mapped = new ArrayList<>();
      visit.node().elements()
            .forEachRemaining(value -> mapped.add(value.isTextual() ? value.asText() : value.toString()));
      return mapped.stream().filter(value -> !value.startsWith(INTERNAL) && !SCHEMA_NAME.matcher(value).matches())
            .findFirst();
   }

   /**
    * Example data swagger-parser keeps as written: {@code example} or
    * {@code default} of a schema, a media type, a parameter or a header; a
    * schema's {@code examples} list; the {@code value} of a named example. Never
    * under {@code callbacks}, whose keys are expressions.
    */
   private static boolean exampleData(Visit child) {
      if (child.callback() || child.entry()) {
         return false;
      }
      String key = child.key(0);
      if (EXAMPLE_DATA.contains(key)) {
         return holdsExamples(child);
      }
      if (EXAMPLES.equals(key)) {
         return child.node().isArray();
      }
      return VALUE.equals(key) && child.holderEntry() && EXAMPLES.equals(child.key(2));
   }

   /**
    * The node holding the child is a schema, a media type, a parameter or a
    * header.
    */
   private static boolean holdsExamples(Visit child) {
      String holder = child.key(1);
      String outer = child.key(2);
      return !child.holderEntry() && SCHEMA_KEYS.contains(holder)
            || child.holderEntry() && (SCHEMA_MAPS.contains(outer) || HOLDERS_OF_EXAMPLES.contains(outer))
            || ITEM.equals(holder) && (SCHEMA_LISTS.contains(outer) || HOLDERS_OF_EXAMPLES.contains(outer));
   }

   private static boolean internal(JsonNode reference) {
      return reference.isTextual() && reference.asText().startsWith(INTERNAL);
   }

   /**
    * Whether the keys of a node are names ({@code properties}, {@code schemas},
    * {@code content}, …) rather than keywords, whether the node is an entry of
    * such a map, and whether the node holding it is: a key named {@code example}
    * in {@code properties} is a property, not example data.
    */
   private record Roles(boolean names, boolean entry, boolean holderEntry) {
   }

   /**
    * A node, the keys leading to it (its own last), whether it lies under
    * {@code callbacks}, and its roles.
    */
   private record Visit(JsonNode node, List<String> path, boolean callback, Roles roles) {
      static Visit root(JsonNode document) {
         return new Visit(document, List.of(), false, new Roles(false, false, false));
      }

      Visit child(JsonNode value, String key) {
         List<String> keys = new ArrayList<>(path);
         keys.add(key);
         return new Visit(value, List.copyOf(keys), callback || CALLBACKS.equals(key),
               new Roles(!roles.names() && value.isObject() && NAMED_MAPS.contains(key), roles.names(), roles.entry()));
      }

      /** This node is an entry of a map whose keys are names. */
      boolean entry() {
         return roles.entry();
      }

      /** The node holding this one is an entry of a map whose keys are names. */
      boolean holderEntry() {
         return roles.holderEntry();
      }

      /** The key {@code back} steps up from this node: 0 is its own. */
      String key(int back) {
         return back < path.size() ? path.get(path.size() - 1 - back) : "";
      }

      /** This node is the value of {@code last} in the value of {@code first}. */
      boolean under(String first, String last) {
         return key(0).equals(last) && key(1).equals(first);
      }
   }
}
