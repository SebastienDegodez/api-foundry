package io.github.qa.foundry.infrastructure.openapi;

import io.github.qa.foundry.application.contract.port.ContractNotReadable;
import io.github.qa.foundry.application.contract.port.ContractOutlines;
import io.github.qa.foundry.domain.contract.ContractOutline;
import io.github.qa.foundry.domain.contract.ContractReferences;
import io.github.qa.foundry.domain.contract.ContractTerms;
import io.github.qa.foundry.domain.contract.DeclaredResponse;
import io.github.qa.foundry.domain.contract.DeclaredResponses;
import io.github.qa.foundry.domain.contract.Location;
import io.github.qa.foundry.domain.contract.OperationOutline;
import io.github.qa.foundry.domain.contract.OperationOutlines;
import io.github.qa.foundry.domain.contract.OutlineBody;
import io.github.qa.foundry.domain.contract.PropertyName;
import io.github.qa.foundry.domain.contract.PropertyNames;
import io.github.qa.foundry.domain.contract.Reference;
import io.github.qa.foundry.domain.contract.ResponseBody;
import io.github.qa.foundry.domain.contract.Site;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.OperationKey;
import java.io.StringReader;
import java.util.ArrayList;
import java.util.Collections;
import java.util.HashSet;
import java.util.IdentityHashMap;
import java.util.LinkedHashSet;
import java.util.List;
import java.util.Locale;
import java.util.Optional;
import java.util.Set;
import org.yaml.snakeyaml.LoaderOptions;
import org.yaml.snakeyaml.Yaml;
import org.yaml.snakeyaml.error.YAMLException;
import org.yaml.snakeyaml.nodes.MappingNode;
import org.yaml.snakeyaml.nodes.Node;
import org.yaml.snakeyaml.nodes.NodeTuple;
import org.yaml.snakeyaml.nodes.ScalarNode;
import org.yaml.snakeyaml.nodes.SequenceNode;

/**
 * Anti-Corruption Layer of the contract audit (E1.9): reads an OpenAPI 3.x
 * document, YAML or JSON, as SnakeYAML's node tree, which keeps the line of
 * each node, and translates it into a {@link ContractOutline}. Collects each
 * operation's responses, every {@code $ref} with its line, every JSON pointer
 * the document declares, and the names of parameters (headers aside) and of
 * schema properties; never the content of an example. Reads only: no rule is
 * applied here. A document that would make the walk loop or grow beyond its own
 * text — a recursive anchor, an alias bomb — and a key written twice in one
 * mapping are not readable: they are refused, never walked.
 */
public final class YamlContractOutlines implements ContractOutlines {
   private static final Set<String> METHODS = Set.of("get", "put", "post", "delete", "options", "head", "patch",
         "trace");
   private static final int CODE_POINT_LIMIT = 8 * 1024 * 1024;
   private static final int ALIAS_LIMIT = 10;
   private static final int EXHAUSTED = 0;

   /**
    * Nodes a walk may visit beyond the document's length: a document without alias
    * never has more nodes than characters.
    */
   private static final int NODE_ALLOWANCE = 10_000;

   @Override
   public ContractOutline outline(String content) {
      try {
         return outlined(content);
      } catch (ContractNotReadable refused) {
         throw refused;
      } catch (RuntimeException | StackOverflowError broken) {
         throw new ContractNotReadable(broken);
      }
   }

   private static ContractOutline outlined(String content) {
      MappingNode root = mapping(document(content)).orElseThrow(ContractNotReadable::new);
      requireOpenApi3(root);
      Walk walk = new Walk(content.length() + NODE_ALLOWANCE);
      walk.visit(root, List.of());
      return new ContractOutline(identity(root), new OutlineBody(new OperationOutlines(walk.operations),
            new ContractTerms(new ContractReferences(walk.references, walk.declared), new PropertyNames(walk.names))));
   }

   private static Node document(String content) {
      try {
         return compose(content);
      } catch (YAMLException notYaml) {
         return json(content, notYaml);
      }
   }

   /**
    * JSON indented with tabs: a tab outside a string is only whitespace, never a
    * YAML indentation.
    */
   private static Node json(String content, YAMLException notYaml) {
      if (!content.strip().startsWith("{")) {
         throw new ContractNotReadable(notYaml);
      }
      try {
         return compose(content.replace('\t', ' '));
      } catch (YAMLException notJson) {
         throw new ContractNotReadable(notJson);
      }
   }

   private static Node compose(String content) {
      LoaderOptions options = new LoaderOptions();
      options.setCodePointLimit(CODE_POINT_LIMIT);
      options.setMaxAliasesForCollections(ALIAS_LIMIT);
      Node node = new Yaml(options).compose(new StringReader(content));
      return Optional.ofNullable(node).orElseThrow(ContractNotReadable::new);
   }

   private static void requireOpenApi3(MappingNode root) {
      if (!scalar(value(root, "openapi")).filter(version -> version.startsWith("3.")).isPresent()) {
         throw new ContractNotReadable();
      }
   }

   private static ApiIdentity identity(MappingNode root) {
      Optional<MappingNode> info = mapping(value(root, "info"));
      String title = info.flatMap(node -> scalar(value(node, "title"))).filter(text -> !text.isBlank())
            .orElseThrow(ContractNotReadable::new);
      String version = info.flatMap(node -> scalar(value(node, "version"))).filter(text -> !text.isBlank())
            .orElseThrow(ContractNotReadable::new);
      return ApiIdentity.of(title, version);
   }

   private static Node value(MappingNode mapping, String key) {
      return mapping.getValue().stream().filter(tuple -> key.equals(text(tuple.getKeyNode()))).findFirst()
            .map(NodeTuple::getValueNode).orElse(null);
   }

   private static Optional<MappingNode> mapping(Node node) {
      return Optional.ofNullable(node).filter(MappingNode.class::isInstance).map(MappingNode.class::cast);
   }

   private static Optional<String> scalar(Node node) {
      return Optional.ofNullable(node).filter(ScalarNode.class::isInstance).map(ScalarNode.class::cast)
            .map(ScalarNode::getValue);
   }

   private static String text(Node node) {
      return scalar(node).orElse("");
   }

   private static int line(Node node) {
      return node.getStartMark().getLine() + 1;
   }

   /** One pass over the node tree, in document order. */
   private static final class Walk {
      private final List<OperationOutline> operations = new ArrayList<>();
      private final List<Reference> references = new ArrayList<>();
      private final Set<String> declared = new LinkedHashSet<>();
      private final List<PropertyName> names = new ArrayList<>();
      private final Set<Node> ancestry = Collections.newSetFromMap(new IdentityHashMap<>());
      private MappingNode root;
      private int budget;

      Walk(int budget) {
         this.budget = budget;
      }

      void visit(MappingNode document, List<String> path) {
         root = document;
         visitMapping(document, path);
      }

      private void visitNode(Node node, List<String> path) {
         mapping(node).ifPresent(mapping -> visitMapping(mapping, path));
         if (node instanceof SequenceNode sequence) {
            enter(sequence);
            sequence.getValue().forEach(item -> visitNode(item, path));
            ancestry.remove(sequence);
         }
      }

      private void visitMapping(MappingNode mapping, List<String> path) {
         enter(mapping);
         requireUniqueKeys(mapping);
         parameter(mapping, path);
         operation(mapping, path);
         for (NodeTuple tuple : mapping.getValue()) {
            String key = text(tuple.getKeyNode());
            List<String> inner = append(path, key);
            declared.add(pointer(inner));
            entry(tuple, key, path, inner);
         }
         ancestry.remove(mapping);
      }

      /**
       * A collection inside itself (a recursive anchor) or more nodes than the
       * document's text can hold without aliases (an alias bomb): not readable.
       */
      private void enter(Node collection) {
         budget -= Math.max(1, size(collection));
         if (budget < EXHAUSTED || !ancestry.add(collection)) {
            throw new ContractNotReadable();
         }
      }

      private static int size(Node collection) {
         return mapping(collection).map(mapping -> mapping.getValue().size())
               .orElseGet(() -> ((SequenceNode) collection).getValue().size());
      }

      /** {@code post:} written twice in one path item would be outlined twice. */
      private static void requireUniqueKeys(MappingNode mapping) {
         Set<String> keys = new HashSet<>();
         mapping.getValue().stream().map(NodeTuple::getKeyNode).flatMap(key -> scalar(key).stream())
               .filter(key -> !keys.add(key)).findFirst().ifPresent(duplicated -> {
                  throw new ContractNotReadable();
               });
      }

      private void entry(NodeTuple tuple, String key, List<String> path, List<String> inner) {
         if (example(key, path)) {
            return;
         }
         if ("$ref".equals(key)) {
            site(path).ifPresent(site -> references
                  .add(new Reference(text(tuple.getValueNode()), Location.of(site, line(tuple.getKeyNode())))));
            return;
         }
         if ("properties".equals(key)) {
            properties(tuple.getValueNode(), inner);
         }
         visitNode(tuple.getValueNode(), inner);
      }

      private void properties(Node node, List<String> path) {
         site(path).ifPresent(site -> mapping(node).ifPresent(properties -> properties.getValue()
               .forEach(property -> name(text(property.getKeyNode()), site, property.getKeyNode()))));
      }

      private void parameter(MappingNode mapping, List<String> path) {
         Optional<String> place = scalar(value(mapping, "in"));
         Node name = value(mapping, "name");
         if (place.isEmpty() || place.get().equalsIgnoreCase("header") || scalar(name).isEmpty()) {
            return;
         }
         site(path).ifPresent(site -> name(text(name), site, name));
      }

      private void name(String spelling, Site site, Node node) {
         if (!spelling.isBlank()) {
            names.add(new PropertyName(spelling, Location.of(site, line(node))));
         }
      }

      private void operation(MappingNode mapping, List<String> path) {
         if (path.size() != 3 || !"paths".equals(path.get(0)) || !METHODS.contains(path.get(2))) {
            return;
         }
         Site site = operationSite(path.get(1), path.get(2));
         List<DeclaredResponse> responses = mapping(value(mapping, "responses"))
               .map(declared -> declared.getValue().stream().map(Walk::response).toList()).orElseGet(List::of);
         operations.add(new OperationOutline(Location.of(site, line(keyOf(path))), new DeclaredResponses(responses)));
      }

      private Node keyOf(List<String> path) {
         MappingNode operations = mapping(value(mapping(value(root, "paths")).orElseThrow(), path.get(1)))
               .orElseThrow();
         return operations.getValue().stream().filter(tuple -> path.get(2).equals(text(tuple.getKeyNode()))).findFirst()
               .orElseThrow().getKeyNode();
      }

      private static DeclaredResponse response(NodeTuple tuple) {
         Optional<MappingNode> content = mapping(tuple.getValueNode()).flatMap(node -> mapping(value(node, "content")))
               .filter(media -> !media.getValue().isEmpty());
         ResponseBody body = content.map(Walk::body).orElse(ResponseBody.NONE);
         return new DeclaredResponse(text(tuple.getKeyNode()), body);
      }

      private static ResponseBody body(MappingNode content) {
         boolean exemplified = content.getValue().stream().map(NodeTuple::getValueNode)
               .flatMap(media -> mapping(media).stream())
               .anyMatch(media -> value(media, "example") != null || value(media, "examples") != null);
         return exemplified ? ResponseBody.WITH_EXAMPLE : ResponseBody.WITHOUT_EXAMPLE;
      }

      /**
       * The site a node belongs to: the operation under {@code paths}, the first
       * operation of its path for a path-level parameter, the component under
       * {@code components}; none elsewhere.
       */
      private Optional<Site> site(List<String> path) {
         if (path.size() >= 3 && "paths".equals(path.get(0)) && METHODS.contains(path.get(2))) {
            return Optional.of(operationSite(path.get(1), path.get(2)));
         }
         if (path.size() >= 3 && "paths".equals(path.get(0))) {
            return firstMethod(path.get(1)).map(method -> operationSite(path.get(1), method));
         }
         if (path.size() >= 3 && "components".equals(path.get(0))) {
            return Optional.of(Site.component(pointer(path.subList(0, 3))));
         }
         return Optional.empty();
      }

      private Optional<String> firstMethod(String pathTemplate) {
         return mapping(value(root, "paths")).flatMap(paths -> mapping(value(paths, pathTemplate))).flatMap(item -> item
               .getValue().stream().map(tuple -> text(tuple.getKeyNode())).filter(METHODS::contains).findFirst());
      }

      private static Site operationSite(String pathTemplate, String method) {
         return Site.operation(new OperationKey(method.toUpperCase(Locale.ROOT) + " " + pathTemplate));
      }

      /** An example is data, never part of the contract's vocabulary. */
      private static boolean example(String key, List<String> path) {
         return "example".equals(key)
               || ("value".equals(key) && path.size() >= 2 && "examples".equals(path.get(path.size() - 2)));
      }

      private static List<String> append(List<String> path, String key) {
         List<String> inner = new ArrayList<>(path);
         inner.add(key);
         return List.copyOf(inner);
      }

      private static String pointer(List<String> path) {
         StringBuilder pointer = new StringBuilder("#");
         path.forEach(key -> pointer.append('/').append(key.replace("~", "~0").replace("/", "~1")));
         return pointer.toString();
      }
   }
}
