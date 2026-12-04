package io.github.qa.foundry.infrastructure.openapi;

import com.fasterxml.jackson.core.JacksonException;
import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import com.fasterxml.jackson.dataformat.yaml.YAMLMapper;
import io.github.qa.foundry.application.design.port.ContractServers;
import io.github.qa.foundry.domain.design.ContractDocument;
import java.net.URI;
import java.net.URISyntaxException;
import java.util.List;
import java.util.Locale;
import java.util.Optional;
import java.util.regex.Matcher;
import java.util.regex.Pattern;
import java.util.stream.Stream;
import java.util.stream.StreamSupport;

/**
 * The hosts an OpenAPI document's servers name (E2.17): its {@code servers} at
 * the root, on each path and on each operation, a {@code {variable}} taking its
 * default, without port, lower-case. Reads the document's tree with Jackson's
 * YAML reader, never swagger-parser's model: a relative server, or a document
 * it cannot read, gives no host, never a refusal. And the query parameters it
 * declares as API keys, from the same tree.
 */
public final class OpenApiServerHosts implements ContractServers {
   private static final ObjectMapper YAML = new YAMLMapper();
   private static final Pattern VARIABLE = Pattern.compile("\\{([^}]*)}");

   @Override
   public List<String> hostsOf(ContractDocument document) {
      try {
         JsonNode root = Optional.ofNullable(YAML.readTree(document.content())).orElseGet(YAML::nullNode);
         return Stream.concat(Stream.of(root), paths(root)).flatMap(OpenApiServerHosts::servers)
               .flatMap(server -> host(server).stream()).distinct().toList();
      } catch (JacksonException unreadable) {
         return List.of();
      }
   }

   /**
    * The {@code name} of each {@code apiKey} security scheme {@code in: query}, in
    * {@code components.securitySchemes} (OpenAPI 3) or {@code securityDefinitions}
    * (Swagger 2).
    */
   @Override
   public List<String> queryKeysOf(ContractDocument document) {
      try {
         JsonNode root = Optional.ofNullable(YAML.readTree(document.content())).orElseGet(YAML::nullNode);
         return Stream.of(root.path("components").path("securitySchemes"), root.path("securityDefinitions"))
               .flatMap(OpenApiServerHosts::elements)
               .filter(scheme -> "apiKey".equals(scheme.path("type").asText(""))
                     && "query".equals(scheme.path("in").asText("")))
               .map(scheme -> scheme.path("name").asText("").strip()).filter(name -> !name.isEmpty()).distinct()
               .toList();
      } catch (JacksonException unreadable) {
         return List.of();
      }
   }

   /** Each path item and each of its operations. */
   private static Stream<JsonNode> paths(JsonNode root) {
      return elements(root.path("paths"))
            .flatMap(item -> Stream.concat(Stream.of(item), elements(item).filter(JsonNode::isObject)));
   }

   private static Stream<JsonNode> servers(JsonNode node) {
      return StreamSupport.stream(node.path("servers").spliterator(), false);
   }

   private static Stream<JsonNode> elements(JsonNode node) {
      return node.isObject() ? StreamSupport.stream(node.spliterator(), false) : Stream.empty();
   }

   private static Optional<String> host(JsonNode server) {
      String url = server.path("url").asText("");
      Matcher variables = VARIABLE.matcher(url);
      String resolved = variables.replaceAll(variable -> Matcher
            .quoteReplacement(server.path("variables").path(variable.group(1)).path("default").asText("")));
      try {
         return Optional.ofNullable(new URI(resolved).getHost()).map(host -> host.toLowerCase(Locale.ROOT));
      } catch (URISyntaxException notAUrl) {
         return Optional.empty();
      }
   }
}
