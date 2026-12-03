package io.github.qa.foundry.infrastructure.openapi;

import io.github.qa.foundry.application.contract.port.ContractEditor;
import io.github.qa.foundry.application.contract.port.ContractNotReadable;
import io.github.qa.foundry.application.contract.port.EditedContract;
import io.github.qa.foundry.domain.contract.ContractEdit;
import io.github.qa.foundry.domain.contract.ReferenceReplacement;
import io.github.qa.foundry.domain.contract.ResponseAddition;
import java.io.StringReader;
import java.util.ArrayList;
import java.util.Comparator;
import java.util.List;
import java.util.Locale;
import java.util.Optional;
import java.util.function.Predicate;
import java.util.regex.Matcher;
import java.util.regex.Pattern;
import java.util.stream.Stream;
import org.yaml.snakeyaml.DumperOptions;
import org.yaml.snakeyaml.LoaderOptions;
import org.yaml.snakeyaml.Yaml;
import org.yaml.snakeyaml.error.Mark;
import org.yaml.snakeyaml.error.YAMLException;
import org.yaml.snakeyaml.nodes.MappingNode;
import org.yaml.snakeyaml.nodes.Node;
import org.yaml.snakeyaml.nodes.NodeTuple;
import org.yaml.snakeyaml.nodes.ScalarNode;
import org.yaml.snakeyaml.nodes.SequenceNode;

/**
 * The minimal patch of a contract (E1.15): applies the corrections the domain
 * decided to the original text, at the positions of SnakeYAML's node tree,
 * without ever re-serialising the document. A reference is replaced inside its
 * own value, quotes and trailing comment kept; a response is inserted as new
 * lines after the last line of the operation's responses, with the indentation
 * and key quotes of its siblings. Every other line, its comments, {@code $ref}
 * and {@code x-*} extensions, and the line endings and final line ending of the
 * file, stay byte for byte. An edit whose place is not written in block YAML (a
 * JSON contract, a flow mapping {@code {…}}) or no longer found is refused; the
 * others are applied. A text the audit could not read is refused with
 * {@link ContractNotReadable}, with the same limits as
 * {@link YamlContractOutlines}.
 */
public final class YamlContractEditor implements ContractEditor {
   private static final int CODE_POINT_LIMIT = 8 * 1024 * 1024;
   private static final int ALIAS_LIMIT = 10;
   private static final Pattern LINE = Pattern.compile("([^\\r\\n]*)(\\r\\n|\\r|\\n|$)");
   private static final List<String> METHODS = List.of("get", "put", "post", "delete", "options", "head", "patch",
         "trace");

   private final YamlContractOutlines outlines = new YamlContractOutlines();

   @Override
   public EditedContract edit(String content, List<ContractEdit> edits) {
      outlines.outline(content);
      MappingNode root = root(content);
      TextLines text = TextLines.of(content);
      List<ContractEdit> refused = new ArrayList<>();
      List<Replacement> replacements = new ArrayList<>();
      List<Insertion> insertions = new ArrayList<>();
      for (ContractEdit edit : edits) {
         boolean planned = switch (edit) {
            case ReferenceReplacement replacement ->
               replacement(root, text, replacement).map(replacements::add).isPresent();
            case ResponseAddition addition -> insertion(root, addition).map(insertions::add).isPresent();
         };
         if (!planned) {
            refused.add(edit);
         }
      }
      replacements.stream().sorted(Comparator.comparing(Replacement::line).thenComparing(Replacement::start).reversed())
            .forEach(text::replace);
      insertions.stream().sorted(Comparator.comparing(Insertion::after).reversed()).forEach(text::insert);
      return new EditedContract(text.joined(), refused);
   }

   private static MappingNode root(String content) {
      try {
         return mapping(compose(content)).orElseThrow(ContractNotReadable::new);
      } catch (YAMLException notYaml) {
         return mapping(compose(content.replace('\t', ' '))).orElseThrow(ContractNotReadable::new);
      }
   }

   private static Node compose(String content) {
      LoaderOptions options = new LoaderOptions();
      options.setCodePointLimit(CODE_POINT_LIMIT);
      options.setMaxAliasesForCollections(ALIAS_LIMIT);
      return new Yaml(options).compose(new StringReader(content));
   }

   /**
    * The value of the {@code $ref} written at that line with that target, when it
    * fits on one line and holds the target as written.
    */
   private static Optional<Replacement> replacement(MappingNode root, TextLines text, ReferenceReplacement edit) {
      int line = edit.line().number() - 1;
      String target = edit.reference().target();
      return tuples(root).filter(tuple -> "$ref".equals(scalar(tuple.getKeyNode()).orElse("")))
            .filter(tuple -> tuple.getKeyNode().getStartMark().getLine() == line).map(NodeTuple::getValueNode)
            .filter(ScalarNode.class::isInstance).map(ScalarNode.class::cast)
            .filter(value -> target.equals(value.getValue()))
            .filter(value -> value.getStartMark().getLine() == value.getEndMark().getLine()).findFirst()
            .flatMap(value -> text.replacement(value.getStartMark(), value.getEndMark(), target, edit.corrected()));
   }

   /**
    * The lines of the response after the last line of the operation's responses,
    * when they are written in block YAML.
    */
   private static Optional<Insertion> insertion(MappingNode root, ResponseAddition edit) {
      int line = edit.line().number() - 1;
      String method = edit.operation().site().name().split(" ", 2)[0].toLowerCase(Locale.ROOT);
      return mapping(value(root, "paths")).stream().flatMap(paths -> paths.getValue().stream())
            .flatMap(path -> mapping(path.getValueNode()).stream()).flatMap(item -> item.getValue().stream())
            .filter(tuple -> method.equals(scalar(tuple.getKeyNode()).orElse("")))
            .filter(tuple -> tuple.getKeyNode().getStartMark().getLine() == line).findFirst()
            .flatMap(operation -> mapping(operation.getValueNode()))
            .flatMap(operation -> responses(operation).map(responses -> insertion(responses, edit)));
   }

   private static Optional<NodeTuple> responses(MappingNode operation) {
      Predicate<NodeTuple> block = tuple -> mapping(tuple.getValueNode())
            .filter(responses -> responses.getFlowStyle() == DumperOptions.FlowStyle.BLOCK)
            .filter(responses -> !responses.getValue().isEmpty()).isPresent();
      return operation.getValue().stream().filter(tuple -> "responses".equals(scalar(tuple.getKeyNode()).orElse("")))
            .filter(block).filter(tuple -> operation.getFlowStyle() == DumperOptions.FlowStyle.BLOCK).findFirst();
   }

   private static Insertion insertion(NodeTuple responses, ResponseAddition edit) {
      MappingNode statuses = (MappingNode) responses.getValueNode();
      ScalarNode sibling = (ScalarNode) statuses.getValue().getFirst().getKeyNode();
      int indent = sibling.getStartMark().getColumn();
      int step = indent - responses.getKeyNode().getStartMark().getColumn();
      String key = quoted(edit.response().status(), sibling.getScalarStyle());
      return new Insertion(lastLine(statuses.getValue().getLast().getValueNode()),
            List.of(" ".repeat(indent) + key + ":",
                  " ".repeat(indent + step) + "description: " + edit.response().description()));
   }

   private static String quoted(String status, DumperOptions.ScalarStyle style) {
      return switch (style) {
         case SINGLE_QUOTED -> "'" + status + "'";
         case DOUBLE_QUOTED -> "\"" + status + "\"";
         default -> status;
      };
   }

   /**
    * The last line holding this node's text: a block collection ends with its last
    * entry, a scalar or a flow collection with its last character.
    */
   private static int lastLine(Node node) {
      if (node instanceof MappingNode mapping && mapping.getFlowStyle() == DumperOptions.FlowStyle.BLOCK
            && !mapping.getValue().isEmpty()) {
         return lastLine(mapping.getValue().getLast().getValueNode());
      }
      if (node instanceof SequenceNode sequence && sequence.getFlowStyle() == DumperOptions.FlowStyle.BLOCK
            && !sequence.getValue().isEmpty()) {
         return lastLine(sequence.getValue().getLast());
      }
      Mark end = node.getEndMark();
      return end.getColumn() == 0 && end.getLine() > node.getStartMark().getLine() ? end.getLine() - 1 : end.getLine();
   }

   private static Stream<NodeTuple> tuples(Node node) {
      if (node instanceof MappingNode mapping) {
         return mapping.getValue().stream()
               .flatMap(tuple -> Stream.concat(Stream.of(tuple), tuples(tuple.getValueNode())));
      }
      if (node instanceof SequenceNode sequence) {
         return sequence.getValue().stream().flatMap(YamlContractEditor::tuples);
      }
      return Stream.empty();
   }

   private static Node value(MappingNode mapping, String key) {
      return mapping.getValue().stream().filter(tuple -> key.equals(scalar(tuple.getKeyNode()).orElse(""))).findFirst()
            .map(NodeTuple::getValueNode).orElse(null);
   }

   private static Optional<MappingNode> mapping(Node node) {
      return Optional.ofNullable(node).filter(MappingNode.class::isInstance).map(MappingNode.class::cast);
   }

   private static Optional<String> scalar(Node node) {
      return Optional.ofNullable(node).filter(ScalarNode.class::isInstance).map(ScalarNode.class::cast)
            .map(ScalarNode::getValue);
   }

   /** The text of one line from one column to another, replaced. */
   private record Replacement(int line, int start, int end, String text) {
   }

   /** Lines inserted after a line. */
   private record Insertion(int after, List<String> lines) {
   }

   /**
    * A text as its lines and the line ending of each, so that it is joined again
    * byte for byte; the last line has no ending when the text has no final one.
    */
   private static final class TextLines {
      private final List<String> lines;
      private final List<String> endings;

      private TextLines(List<String> lines, List<String> endings) {
         this.lines = lines;
         this.endings = endings;
      }

      static TextLines of(String content) {
         List<String> lines = new ArrayList<>();
         List<String> endings = new ArrayList<>();
         Matcher matcher = LINE.matcher(content);
         int from = 0;
         while (from < content.length() && matcher.find(from)) {
            lines.add(matcher.group(1));
            endings.add(matcher.group(2));
            from = matcher.end();
         }
         return new TextLines(lines, endings);
      }

      /** The span of a one-line value, where the target is replaced, quotes kept. */
      Optional<Replacement> replacement(Mark start, Mark end, String target, String corrected) {
         String line = lines.get(start.getLine());
         int from = line.offsetByCodePoints(0, start.getColumn());
         int to = line.offsetByCodePoints(0, end.getColumn());
         String written = line.substring(from, to);
         return Optional.of(written.indexOf(target)).filter(at -> at >= 0)
               .map(at -> new Replacement(start.getLine(), from, to, written.replace(target, corrected)));
      }

      void replace(Replacement replacement) {
         String line = lines.get(replacement.line());
         lines.set(replacement.line(),
               line.substring(0, replacement.start()) + replacement.text() + line.substring(replacement.end()));
      }

      void insert(Insertion insertion) {
         int after = insertion.after();
         String last = endings.get(after);
         String ending = Optional.of(last).filter(text -> !text.isEmpty()).orElseGet(this::firstEnding);
         endings.set(after, ending);
         lines.addAll(after + 1, insertion.lines());
         List<String> added = new ArrayList<>(insertion.lines().stream().map(line -> ending).toList());
         added.set(added.size() - 1, last);
         endings.addAll(after + 1, added);
      }

      private String firstEnding() {
         return endings.stream().filter(text -> !text.isEmpty()).findFirst().orElse("\n");
      }

      String joined() {
         StringBuilder text = new StringBuilder();
         for (int index = 0; index < lines.size(); index++) {
            text.append(lines.get(index)).append(endings.get(index));
         }
         return text.toString();
      }
   }
}
