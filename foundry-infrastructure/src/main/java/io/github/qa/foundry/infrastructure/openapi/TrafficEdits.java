package io.github.qa.foundry.infrastructure.openapi;

import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import io.github.qa.foundry.domain.contract.AddedOperation;
import io.github.qa.foundry.domain.contract.ContractEdit;
import io.github.qa.foundry.domain.contract.DepartedField;
import io.github.qa.foundry.domain.contract.EnumExtension;
import io.github.qa.foundry.domain.contract.LinkAddition;
import io.github.qa.foundry.domain.contract.OperationAddition;
import io.github.qa.foundry.domain.contract.RequiredRelease;
import io.github.qa.foundry.domain.contract.StatusDeclaration;
import io.github.qa.foundry.infrastructure.openapi.YamlContractEditor.Insertion;
import io.github.qa.foundry.infrastructure.openapi.YamlContractEditor.LineChange;
import io.github.qa.foundry.infrastructure.openapi.YamlContractEditor.Removal;
import io.github.qa.foundry.infrastructure.openapi.YamlContractEditor.Replacement;
import io.github.qa.foundry.infrastructure.openapi.YamlContractEditor.TextLines;
import java.util.ArrayList;
import java.util.HashSet;
import java.util.LinkedHashMap;
import java.util.Map;
import java.util.List;
import java.util.Locale;
import java.util.Optional;
import java.util.Set;
import java.util.regex.Pattern;
import java.util.stream.Stream;
import org.yaml.snakeyaml.DumperOptions;
import org.yaml.snakeyaml.nodes.MappingNode;
import org.yaml.snakeyaml.nodes.Node;
import org.yaml.snakeyaml.nodes.NodeTuple;
import org.yaml.snakeyaml.nodes.ScalarNode;
import org.yaml.snakeyaml.nodes.SequenceNode;

/**
 * Where the edits that bring a contract in line with its traffic apply, and the
 * text they write (E2.10, E2.13): found from the operation, {@code paths} then
 * its method, down to the schema of the request body or of the response of that
 * status, then property by property, following local {@code $ref}
 * ({@code #/components/…}), at most {@link #HOPS} of them and {@link #LEVELS}
 * levels. A value joins the end of an {@code enum} and a name leaves a
 * {@code required} list, written in block YAML or as a flow list on one line; a
 * response is added after the operation's last; an operation is added at the
 * end of its path item, or with its path item at the end of {@code paths}.
 * Anything else (an alias, a flow collection on several lines, a JSON contract,
 * a place not found, a response or an operation already declared) is none: the
 * edit is refused, the contract left as it is.
 */
final class TrafficEdits {
   static final int HOPS = 16;
   static final int LEVELS = 16;
   private static final ObjectMapper JSON = new ObjectMapper();
   private static final Pattern PLAIN = Pattern.compile("[A-Za-z_][A-Za-z0-9_.\\-]*");
   private static final Set<String> RESERVED = Set.of("true", "false", "null", "yes", "no", "on", "off", "y", "n", "~");
   private static final Pattern FLOW_NAMES = Pattern.compile("\\[\\s*[^\\[\\]{}#]*\\]");
   private static final Pattern PATH = Pattern.compile("/[A-Za-z0-9/{}_.\\-~]*");
   private static final Pattern ITEM_PREFIX = Pattern.compile("\\s*-\\s+");
   private static final String REQUEST = "request";
   private static final String LINKS = "links";

   private final MappingNode root;
   private final TextLines text;
   private final Map<String, PlannedLines> pathItems = new LinkedHashMap<>();
   private final Set<String> planned = new HashSet<>();
   private final Map<String, PlannedLines> responseLinks = new LinkedHashMap<>();

   TrafficEdits(MappingNode root, TextLines text) {
      this.root = root;
      this.text = text;
   }

   /** The values at the end of the field's enumeration. */
   Optional<Planned> enumeration(EnumExtension edit) {
      List<String> values = edit.values().stream().map(TrafficEdits::yaml).flatMap(Optional::stream).toList();
      if (values.size() != edit.values().size()) {
         return Optional.empty();
      }
      return field(edit.field()).flatMap(schema -> sequence(schema, "enum"))
            .flatMap(sequence -> appended(sequence, values));
   }

   /** The field's name out of its object's {@code required} list. */
   Optional<Planned> release(RequiredRelease edit) {
      List<String> names = edit.field().place().trail().names();
      if (names.isEmpty()) {
         return Optional.empty();
      }
      String name = names.getLast();
      return schema(edit.field(), names.subList(0, names.size() - 1))
            .flatMap(object -> required(object).flatMap(entry -> released(entry, name)));
   }

   /** The response after the operation's last one, unless it is declared. */
   Optional<Insertion> status(StatusDeclaration edit) {
      return operation(edit.operation().value())
            .filter(operation -> responses(operation).flatMap(YamlContractEditor::mapping).stream()
                  .flatMap(responses -> responses.getValue().stream())
                  .noneMatch(response -> YamlContractEditor.scalar(response.getKeyNode()).orElse("")
                        .equals(edit.response().status())))
            .flatMap(YamlContractEditor::responses)
            .flatMap(responses -> YamlContractEditor.insertion(responses, text, edit.response()));
   }

   /**
    * The link under the {@code links} of the operation's response of that status
    * (E3.7): after the last link, with their indentation, when the response has
    * them in block YAML, otherwise under a {@code links} key added after the
    * response's last line, with the indentation of its keys; the links of one
    * response under one key, however many ({@link #responseLinks()}). Never a name
    * the response's links hold, nor one planned already, nor a response written as
    * a {@code $ref}: its links would be those of the shared component, and a
    * sibling of {@code $ref} is ignored.
    */
   boolean link(LinkAddition edit) {
      String response = edit.site().operation().value() + " " + edit.site().status();
      return operation(edit.site().operation().value()).flatMap(TrafficEdits::responses).flatMap(TrafficEdits::block)
            .flatMap(responses -> tuple(responses, edit.site().status()))
            .filter(
                  found -> block(found.getValueNode()).filter(body -> !body.getValue().isEmpty())
                        .filter(body -> member(body, "$ref").isEmpty()).isPresent())
            .flatMap(found -> place(found, edit))
            .filter(place -> planned.add(response + " " + edit.link().heading().name()))
            .map(place -> responseLinks
                  .computeIfAbsent(response, key -> new PlannedLines(place.after(), new ArrayList<>(place.header())))
                  .lines().addAll(lines(edit, place.column(), place.step())))
            .isPresent();
   }

   /**
    * The new links, each response's after its line, under its {@code links} key
    * when the response had none.
    */
   List<Insertion> responseLinks() {
      return responseLinks.values().stream().map(links -> new Insertion(links.after(), List.copyOf(links.lines())))
            .toList();
   }

   private Optional<LinkPlace> place(NodeTuple response, LinkAddition edit) {
      MappingNode body = (MappingNode) response.getValueNode();
      int indent = body.getValue().getFirst().getKeyNode().getStartMark().getColumn();
      int step = indent - response.getKeyNode().getStartMark().getColumn();
      Optional<NodeTuple> links = tuple(body, LINKS);
      if (links.isPresent()) {
         return appended(links.get(), edit);
      }
      return YamlContractEditor.lastLine(body.getValue().getLast(), text).filter(text::holds)
            .map(after -> new LinkPlace(after, List.of(" ".repeat(indent) + LINKS + ":"), indent + step, step));
   }

   /** After the response's last link, indented as its links are. */
   private Optional<LinkPlace> appended(NodeTuple links, LinkAddition edit) {
      int key = links.getKeyNode().getStartMark().getColumn();
      return block(links.getValueNode()).filter(named -> !named.getValue().isEmpty())
            .filter(named -> member(named, edit.link().heading().name()).isEmpty()).flatMap(named -> YamlContractEditor
                  .lastLine(named.getValue().getLast(), text).filter(text::holds).map(after -> {
                     int column = named.getValue().getFirst().getKeyNode().getStartMark().getColumn();
                     return new LinkPlace(after, List.of(), column, column - key);
                  }));
   }

   /**
    * The lines of one link: its name, the {@code operationId} it calls, its
    * parameters and its description.
    */
   private static List<String> lines(LinkAddition edit, int indent, int step) {
      String at = " ".repeat(indent + step);
      List<String> lines = new ArrayList<>();
      lines.add(" ".repeat(indent) + scalar(edit.link().heading().name()) + ":");
      lines.add(at + "operationId: " + scalar(edit.link().call().operation()));
      lines.add(at + "parameters:");
      edit.link().call().parameters().forEach((parameter, expression) -> lines
            .add(at + " ".repeat(step) + scalar(parameter) + ": " + scalar(expression)));
      lines.add(at + "description: " + scalar(edit.link().heading().description()));
      return lines;
   }

   /**
    * A text written as YAML reads it back: a plain word, else a double-quoted
    * string.
    */
   private static String scalar(String text) {
      boolean plain = PLAIN.matcher(text).matches() && !RESERVED.contains(text.toLowerCase(Locale.ROOT));
      return plain ? text : JSON.getNodeFactory().textNode(text).toString();
   }

   private static Optional<NodeTuple> tuple(MappingNode mapping, String key) {
      return mapping.getValue().stream()
            .filter(tuple -> key.equals(YamlContractEditor.scalar(tuple.getKeyNode()).orElse(null)))
            .filter(YamlContractEditor::written).findFirst();
   }

   /**
    * The operation at the end of its path item, or in a new path item at the end
    * of {@code paths}, one per path however many operations it gets
    * ({@link #pathItems()}); never one the contract declares, nor one planned
    * already.
    */
   Optional<Planned> operation(OperationAddition edit) {
      String[] operation = edit.operation().value().split(" ", 2);
      if (operation.length < 2 || !PATH.matcher(operation[1]).matches()) {
         return Optional.empty();
      }
      String method = operation[0].toLowerCase(Locale.ROOT);
      String path = operation[1];
      return paths().flatMap(paths -> block(paths.getValueNode()).flatMap(items -> {
         int indent = items.getValue().getFirst().getKeyNode().getStartMark().getColumn();
         int step = indent - paths.getKeyNode().getStartMark().getColumn();
         Optional<NodeTuple> item = items.getValue().stream()
               .filter(tuple -> path.equals(YamlContractEditor.scalar(tuple.getKeyNode()).orElse(""))).findFirst();
         List<Integer> place = List.of(-1, planned.size());
         if (item.isPresent()) {
            return item.filter(YamlContractEditor::written).flatMap(found -> block(found.getValueNode()))
                  .filter(methods -> methods.getValue().stream()
                        .noneMatch(tuple -> method.equals(YamlContractEditor.scalar(tuple.getKeyNode()).orElse(""))))
                  .filter(methods -> planned.add(edit.operation().value()))
                  .flatMap(methods -> YamlContractEditor.lastLine(methods.getValue().getLast(), text)
                        .filter(text::holds).map(after -> new Planned(place, List.of(),
                              List.of(new Insertion(after, lines(method, edit.addition(), indent + step, step))))));
         }
         return YamlContractEditor.lastLine(items.getValue().getLast(), text).filter(text::holds)
               .filter(after -> planned.add(edit.operation().value())).map(after -> {
                  pathItems.computeIfAbsent(path, created -> new PlannedLines(after, new ArrayList<>())).lines()
                        .addAll(lines(method, edit.addition(), indent + step, step));
                  return new Planned(place, List.of(), List.of());
               });
      }));
   }

   /**
    * The new path items, each after the last line of {@code paths} with all the
    * operations planned under it, in the order of their first one.
    */
   List<Insertion> pathItems() {
      return paths().flatMap(paths -> block(paths.getValueNode())).map(items -> {
         int indent = items.getValue().getFirst().getKeyNode().getStartMark().getColumn();
         return pathItems.entrySet().stream()
               .map(item -> new Insertion(item.getValue().after(), Stream
                     .concat(Stream.of(" ".repeat(indent) + item.getKey() + ":"), item.getValue().lines().stream())
                     .toList()))
               .toList();
      }).orElse(List.of());
   }

   /**
    * Whether this contract holds what the edit meant: the values in the
    * enumeration, the name out of its {@code required} list, the response, the
    * operation; an edit of the audit holds as its place is checked when planned.
    */
   boolean holds(ContractEdit edit) {
      return switch (edit) {
         case EnumExtension extension -> field(extension.field()).flatMap(schema -> sequence(schema, "enum"))
               .map(sequence -> sequence.getValue().stream().map(YamlContractEditor::scalar).flatMap(Optional::stream)
                     .toList().containsAll(extension.values().stream().map(TrafficEdits::read).toList()))
               .orElse(false);
         case RequiredRelease release -> released(release);
         case StatusDeclaration declaration ->
            operation(declaration.operation().value()).flatMap(TrafficEdits::responses).flatMap(TrafficEdits::block)
                  .flatMap(responses -> member(responses, declaration.response().status())).isPresent();
         case OperationAddition addition -> operation(addition.operation().value()).isPresent();
         case LinkAddition addition -> operation(addition.site().operation().value()).flatMap(TrafficEdits::responses)
               .flatMap(TrafficEdits::block).flatMap(responses -> member(responses, addition.site().status()))
               .flatMap(TrafficEdits::block).flatMap(response -> member(response, LINKS)).flatMap(TrafficEdits::block)
               .flatMap(links -> member(links, addition.link().heading().name())).isPresent();
         default -> true;
      };
   }

   private boolean released(RequiredRelease edit) {
      List<String> names = edit.field().place().trail().names();
      String name = names.getLast();
      return schema(edit.field(), names.subList(0, names.size() - 1))
            .map(object -> required(object).map(entry -> ((SequenceNode) entry.getValueNode()).getValue().stream()
                  .noneMatch(node -> name.equals(YamlContractEditor.scalar(node).orElse(null)))).orElse(true))
            .orElse(false);
   }

   /**
    * A value given as JSON, as YAML reads it back: its text, or as JSON writes it.
    */
   private static String read(String value) {
      try {
         JsonNode node = JSON.readTree(value);
         return node.isTextual() ? node.textValue() : node.toString();
      } catch (Exception unreadable) {
         return value;
      }
   }

   private static List<String> lines(String method, AddedOperation operation, int indent, int step) {
      String at = " ".repeat(indent);
      String one = " ".repeat(step);
      List<String> lines = new ArrayList<>();
      lines.add(at + method + ":");
      if (!operation.parameters().isEmpty()) {
         lines.add(at + one + "parameters:");
         operation.parameters()
               .forEach(parameter -> lines.addAll(List.of(at + one + one + "- name: " + parameter,
                     at + one + one + "  in: path", at + one + one + "  required: true", at + one + one + "  schema:",
                     at + one + one + "    type: string")));
      }
      lines.add(at + one + "responses:");
      lines.add(at + one + one + "\"" + operation.response().status() + "\":");
      lines.add(at + one + one + one + "description: " + operation.response().description());
      return lines;
   }

   private Optional<NodeTuple> paths() {
      return YamlContractEditor.entry(root, "paths")
            .filter(paths -> block(paths.getValueNode()).filter(items -> !items.getValue().isEmpty()).isPresent());
   }

   /**
    * The operation the contract declares for {@code METHOD /path}, in block YAML.
    */
   private Optional<MappingNode> operation(String key) {
      String[] operation = key.split(" ", 2);
      if (operation.length < 2) {
         return Optional.empty();
      }
      return paths().flatMap(paths -> block(paths.getValueNode())).flatMap(items -> member(items, operation[1]))
            .flatMap(TrafficEdits::block).flatMap(item -> member(item, operation[0].toLowerCase(Locale.ROOT)))
            .flatMap(TrafficEdits::block);
   }

   private static Optional<Node> responses(MappingNode operation) {
      return member(operation, "responses");
   }

   /** The schema of the field, from its operation down its names. */
   private Optional<MappingNode> field(DepartedField field) {
      return schema(field, field.place().trail().names());
   }

   private Optional<MappingNode> schema(DepartedField field, List<String> names) {
      if (!"body".equals(field.place().trail().location()) || names.size() > LEVELS) {
         return Optional.empty();
      }
      Optional<MappingNode> schema = operation(field.operation().value())
            .flatMap(operation -> body(operation, field.place().part())).flatMap(this::resolved);
      for (String name : names) {
         schema = schema.flatMap(object -> member(object, "properties")).flatMap(TrafficEdits::block)
               .flatMap(properties -> member(properties, name)).flatMap(this::resolved);
      }
      return schema;
   }

   /** The schema of the request body, or of the response of that status. */
   private static Optional<Node> body(MappingNode operation, String part) {
      Optional<Node> owner = REQUEST.equals(part)
            ? member(operation, "requestBody")
            : responses(operation).flatMap(TrafficEdits::block).flatMap(responses -> member(responses, part));
      return owner.flatMap(TrafficEdits::block).flatMap(body -> member(body, "content")).flatMap(TrafficEdits::block)
            .flatMap(TrafficEdits::json).flatMap(TrafficEdits::block).flatMap(media -> member(media, "schema"));
   }

   /**
    * The JSON media type of a content: {@code application/json} first, else the
    * first {@code +json}.
    */
   private static Optional<Node> json(MappingNode content) {
      return content.getValue().stream().filter(YamlContractEditor::written)
            .filter(tuple -> YamlContractEditor.scalar(tuple.getKeyNode()).orElse("").toLowerCase(Locale.ROOT)
                  .matches("application/([a-z0-9.\\-]+\\+)?json(;.*)?"))
            .findFirst().map(NodeTuple::getValueNode);
   }

   /**
    * A schema with its local {@code $ref} followed, at most {@link #HOPS} of them.
    */
   private Optional<MappingNode> resolved(Node schema) {
      Optional<MappingNode> current = block(schema);
      for (int hop = 0; hop <= HOPS; hop++) {
         Optional<String> reference = current.flatMap(node -> member(node, "$ref")).flatMap(YamlContractEditor::scalar);
         if (reference.isEmpty()) {
            return current;
         }
         current = reference.flatMap(this::target);
      }
      return Optional.empty();
   }

   /** The node a local reference {@code #/components/schemas/Order} names. */
   private Optional<MappingNode> target(String reference) {
      if (!reference.startsWith("#/")) {
         return Optional.empty();
      }
      Optional<MappingNode> node = Optional.of(root);
      for (String token : reference.substring(2).split("/", -1)) {
         String name = token.replace("~1", "/").replace("~0", "~");
         node = node.flatMap(mapping -> member(mapping, name)).flatMap(TrafficEdits::block);
      }
      return node;
   }

   private static Optional<SequenceNode> sequence(MappingNode schema, String key) {
      return member(schema, key).filter(SequenceNode.class::isInstance).map(SequenceNode.class::cast);
   }

   private Optional<Planned> appended(SequenceNode sequence, List<String> values) {
      List<Integer> place = List.of(sequence.getStartMark().getLine(), sequence.getStartMark().getColumn());
      if (sequence.getFlowStyle() == DumperOptions.FlowStyle.FLOW) {
         return flowLine(sequence).flatMap(line -> {
            int close = line.offsetByCodePoints(0, sequence.getEndMark().getColumn()) - 1;
            String before = line.substring(0, close).stripTrailing();
            String joined = String.join(", ", values);
            String added = before.endsWith("[") ? joined : ", " + joined;
            return Optional.of(new Planned(place,
                  List.of(new Replacement(sequence.getStartMark().getLine(), before.length(), close, added)),
                  List.of()));
         });
      }
      return lastItemPrefix(sequence).map(prefix -> new Planned(place, List.of(),
            List.of(new Insertion(sequence.getValue().getLast().getEndMark().getLine(),
                  values.stream().map(value -> prefix + value).toList()))));
   }

   private Optional<NodeTuple> required(MappingNode object) {
      return object.getValue().stream()
            .filter(tuple -> "required".equals(YamlContractEditor.scalar(tuple.getKeyNode()).orElse("")))
            .filter(YamlContractEditor::written).filter(tuple -> tuple.getValueNode() instanceof SequenceNode)
            .findFirst();
   }

   private Optional<Planned> released(NodeTuple entry, String name) {
      SequenceNode sequence = (SequenceNode) entry.getValueNode();
      List<Node> items = sequence.getValue();
      Optional<Node> item = items.stream().filter(node -> name.equals(YamlContractEditor.scalar(node).orElse(null)))
            .findFirst();
      if (item.isEmpty()) {
         return Optional.empty();
      }
      Node found = item.get();
      List<Integer> place = List.of(found.getStartMark().getLine(), found.getStartMark().getColumn());
      if (sequence.getFlowStyle() == DumperOptions.FlowStyle.FLOW) {
         return flowLine(sequence).flatMap(line -> {
            int open = line.offsetByCodePoints(0, sequence.getStartMark().getColumn());
            int close = line.offsetByCodePoints(0, sequence.getEndMark().getColumn());
            String written = line.substring(open, close);
            if (!FLOW_NAMES.matcher(written).matches()) {
               return Optional.empty();
            }
            List<String> kept = items.stream().filter(node -> node != found)
                  .map(node -> line.substring(line.offsetByCodePoints(0, node.getStartMark().getColumn()),
                        line.offsetByCodePoints(0, node.getEndMark().getColumn())))
                  .toList();
            return Optional.of(new Planned(place, List.of(
                  new Replacement(sequence.getStartMark().getLine(), open, close, "[" + String.join(", ", kept) + "]")),
                  List.of()));
         });
      }
      int line = found.getStartMark().getLine();
      boolean alone = found.getEndMark().getLine() == line && text.line(line)
            .filter(written -> ITEM_PREFIX
                  .matcher(written.substring(0, written.offsetByCodePoints(0, found.getStartMark().getColumn())))
                  .matches())
            .isPresent();
      if (!alone) {
         return Optional.empty();
      }
      if (items.size() > 1) {
         return Optional.of(new Planned(place, List.of(), List.of(new Removal(line))));
      }
      int key = entry.getKeyNode().getEndMark().getLine();
      return text.line(key).filter(written -> written.stripTrailing().endsWith(":"))
            .map(written -> new Planned(place, List
                  .of(new Replacement(key, written.stripTrailing().length(), written.stripTrailing().length(), " []")),
                  List.of(new Removal(line))));
   }

   /** The line a flow collection is written on, when it starts and ends there. */
   private Optional<String> flowLine(SequenceNode sequence) {
      return Optional.of(sequence).filter(node -> node.getStartMark().getLine() == node.getEndMark().getLine())
            .flatMap(node -> text.line(node.getStartMark().getLine()))
            .filter(line -> line.offsetByCodePoints(0, sequence.getEndMark().getColumn()) > 0
                  && line.charAt(line.offsetByCodePoints(0, sequence.getEndMark().getColumn()) - 1) == ']');
   }

   /**
    * The text before the last item of a block sequence, {@code "      - "}, when
    * it is alone on its line.
    */
   private Optional<String> lastItemPrefix(SequenceNode sequence) {
      return Optional.of(sequence.getValue()).filter(items -> !items.isEmpty()).map(List::getLast)
            .filter(ScalarNode.class::isInstance)
            .filter(item -> item.getStartMark().getLine() == item.getEndMark().getLine())
            .flatMap(item -> text.line(item.getStartMark().getLine())
                  .map(line -> line.substring(0, line.offsetByCodePoints(0, item.getStartMark().getColumn()))))
            .filter(prefix -> ITEM_PREFIX.matcher(prefix).matches());
   }

   /**
    * A value given as JSON, written as YAML writes it: a plain word when it reads
    * back the same, a double-quoted string otherwise; a number, a boolean or null
    * as it is.
    */
   static Optional<String> yaml(String value) {
      try {
         JsonNode node = JSON.readTree(value);
         if (node == null || node.isContainerNode() || node.isMissingNode()) {
            return Optional.empty();
         }
         if (!node.isTextual()) {
            return Optional.of(node.toString());
         }
         String text = node.textValue();
         boolean plain = PLAIN.matcher(text).matches() && !RESERVED.contains(text.toLowerCase(Locale.ROOT));
         return Optional.of(plain ? text : node.toString());
      } catch (Exception unreadable) {
         return Optional.empty();
      }
   }

   private static Optional<Node> member(MappingNode mapping, String key) {
      return mapping.getValue().stream()
            .filter(tuple -> key.equals(YamlContractEditor.scalar(tuple.getKeyNode()).orElse(null)))
            .filter(YamlContractEditor::written).findFirst().map(NodeTuple::getValueNode);
   }

   private static Optional<MappingNode> block(Node node) {
      return YamlContractEditor.mapping(node)
            .filter(mapping -> mapping.getFlowStyle() == DumperOptions.FlowStyle.BLOCK);
   }

   /**
    * Lines to add after a line, growing as planned: the operations of a new path
    * item, the links of a response.
    */
   private record PlannedLines(int after, List<String> lines) {
   }

   /**
    * Where the links of a response go: after a line, under a {@code links} key to
    * add or not, at a column, each level one step deeper.
    */
   private record LinkPlace(int after, List<String> header, int column, int step) {
   }

   /**
    * The changes of one edit at one place: replacements in lines, and whole lines.
    */
   record Planned(List<Integer> place, List<Replacement> replacements, List<LineChange> lines) {
      boolean into(List<Replacement> allReplacements, List<LineChange> allLines) {
         allReplacements.addAll(replacements);
         allLines.addAll(lines);
         return true;
      }
   }
}
