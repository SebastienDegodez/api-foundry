package io.github.qa.foundry.infrastructure.openapi;

import io.github.qa.foundry.application.contract.port.ContractEditor;
import io.github.qa.foundry.application.contract.port.ContractNotReadable;
import io.github.qa.foundry.application.contract.port.EditedContract;
import io.github.qa.foundry.domain.contract.AddedResponse;
import io.github.qa.foundry.domain.contract.ContractEdit;
import io.github.qa.foundry.domain.contract.EnumExtension;
import io.github.qa.foundry.domain.contract.LinkAddition;
import io.github.qa.foundry.domain.contract.OperationAddition;
import io.github.qa.foundry.domain.contract.RequiredRelease;
import io.github.qa.foundry.domain.contract.StatusDeclaration;
import io.github.qa.foundry.domain.contract.ReferenceReplacement;
import io.github.qa.foundry.domain.contract.ResponseAddition;
import java.io.StringReader;
import java.util.ArrayList;
import java.util.Comparator;
import java.util.HashSet;
import java.util.List;
import java.util.Locale;
import java.util.Optional;
import java.util.Set;
import java.util.function.Predicate;
import java.util.regex.Matcher;
import java.util.regex.Pattern;
import java.util.stream.IntStream;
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
 * JSON contract, a flow mapping {@code {…}}), written through an alias
 * ({@code *name}, whose node SnakeYAML places at its anchor) or no longer found
 * is refused; the others are applied. Lines are cut where SnakeYAML cuts them
 * (also at U+0085, U+2028 and U+2029), so that its line numbers name the same
 * lines. A patch whose text could no longer be read is refused whole. A text
 * the audit could not read is refused with {@link ContractNotReadable}, with
 * the same limits as {@link YamlContractOutlines}.
 */
public final class YamlContractEditor implements ContractEditor {
   private static final int CODE_POINT_LIMIT = 8 * 1024 * 1024;
   private static final int ALIAS_LIMIT = 10;
   private static final Pattern LINE = Pattern
         .compile("([^\\r\\n\\u0085\\u2028\\u2029]*)(\\r\\n|\\r|\\n|\\u0085|\\u2028|\\u2029|$)");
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
      List<LineChange> lineChanges = new ArrayList<>();
      Set<List<Integer>> spans = new HashSet<>();
      TrafficEdits traffic = new TrafficEdits(root, text);
      for (ContractEdit edit : edits) {
         boolean planned = switch (edit) {
            case ReferenceReplacement replacement -> replacement(root, text, replacement)
                  .filter(span -> spans.add(List.of(span.line(), span.start()))).map(replacements::add).isPresent();
            case ResponseAddition addition -> insertion(root, text, addition).map(lineChanges::add).isPresent();
            case EnumExtension extension -> traffic.enumeration(extension).filter(change -> spans.add(change.place()))
                  .map(change -> change.into(replacements, lineChanges)).isPresent();
            case RequiredRelease release -> traffic.release(release).filter(change -> spans.add(change.place()))
                  .map(change -> change.into(replacements, lineChanges)).isPresent();
            case StatusDeclaration declaration -> traffic.status(declaration).map(lineChanges::add).isPresent();
            case OperationAddition addition ->
               traffic.operation(addition).map(change -> change.into(replacements, lineChanges)).isPresent();
            case LinkAddition addition -> traffic.link(addition);
         };
         if (!planned) {
            refused.add(edit);
         }
      }
      lineChanges.addAll(traffic.pathItems());
      lineChanges.addAll(traffic.responseLinks());
      replacements.stream().sorted(Comparator.comparing(Replacement::line).thenComparing(Replacement::start).reversed())
            .forEach(text::replace);
      applied(lineChanges).forEach(change -> change.applyTo(text));
      List<ContractEdit> kept = edits.stream().filter(edit -> !refused.contains(edit)).toList();
      return readable(text.joined()).filter(revised -> intended(revised, kept))
            .map(revised -> new EditedContract(revised, refused))
            .orElseGet(() -> new EditedContract(content, List.copyOf(edits)));
   }

   /**
    * The line changes in the order they apply: from the last line up; at one line,
    * a removal after the insertions, and the insertions from the outermost to the
    * deepest, each in the reverse of its planning, so that the text after a line
    * reads deepest first, as YAML nests it (the value at the end of an enumeration
    * before the response after it, before the operation after both), each in the
    * order it was planned.
    */
   static List<LineChange> applied(List<LineChange> changes) {
      Comparator<Integer> order = Comparator.<Integer, Integer>comparing(index -> changes.get(index).line())
            .thenComparing(index -> changes.get(index).order()).reversed()
            .thenComparing(index -> changes.get(index).depth()).thenComparing(Comparator.<Integer>reverseOrder());
      return IntStream.range(0, changes.size()).boxed().sorted(order).map(changes::get).toList();
   }

   /**
    * Whether the patched text holds what each kept edit meant: the values in the
    * enumeration, the name out of its list, the response, the operation. A text
    * where a line landed elsewhere (a value folded into the scalar above it) is
    * not one.
    */
   private static boolean intended(String revised, List<ContractEdit> kept) {
      TrafficEdits patched = new TrafficEdits(root(revised), TextLines.of(revised));
      return kept.stream().allMatch(patched::holds);
   }

   /** The patched text, when the audit can still read it: else none. */
   private Optional<String> readable(String revised) {
      try {
         outlines.outline(revised);
         root(revised);
         return Optional.of(revised);
      } catch (ContractNotReadable | YAMLException unreadable) {
         return Optional.empty();
      }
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
            .filter(tuple -> tuple.getKeyNode().getStartMark().getLine() == line).filter(YamlContractEditor::written)
            .map(NodeTuple::getValueNode).filter(ScalarNode.class::isInstance).map(ScalarNode.class::cast)
            .filter(value -> target.equals(value.getValue())).filter(value -> value.getStartMark().getLine() == line)
            .filter(value -> value.getEndMark().getLine() == line).findFirst()
            .flatMap(value -> text.replacement(value.getStartMark(), value.getEndMark(), target, edit.corrected()));
   }

   /**
    * The lines of the response after the last line of the operation's responses,
    * when they are written in block YAML, each node at its own place.
    */
   private static Optional<Insertion> insertion(MappingNode root, TextLines text, ResponseAddition edit) {
      int line = edit.line().number() - 1;
      String method = edit.operation().site().name().split(" ", 2)[0].toLowerCase(Locale.ROOT);
      return entry(root, "paths").flatMap(paths -> mapping(paths.getValueNode())).stream()
            .flatMap(paths -> paths.getValue().stream()).filter(YamlContractEditor::written)
            .flatMap(path -> mapping(path.getValueNode()).stream()).flatMap(item -> item.getValue().stream())
            .filter(tuple -> method.equals(scalar(tuple.getKeyNode()).orElse("")))
            .filter(tuple -> tuple.getKeyNode().getStartMark().getLine() == line).filter(YamlContractEditor::written)
            .findFirst().flatMap(operation -> mapping(operation.getValueNode()))
            .flatMap(operation -> responses(operation))
            .flatMap(responses -> insertion(responses, text, edit.response()));
   }

   static Optional<NodeTuple> responses(MappingNode operation) {
      Predicate<NodeTuple> block = tuple -> mapping(tuple.getValueNode())
            .filter(responses -> responses.getFlowStyle() == DumperOptions.FlowStyle.BLOCK)
            .filter(responses -> !responses.getValue().isEmpty()).isPresent();
      return operation.getValue().stream().filter(tuple -> "responses".equals(scalar(tuple.getKeyNode()).orElse("")))
            .filter(YamlContractEditor::written).filter(block)
            .filter(tuple -> operation.getFlowStyle() == DumperOptions.FlowStyle.BLOCK).findFirst();
   }

   static Optional<Insertion> insertion(NodeTuple responses, TextLines text, AddedResponse response) {
      MappingNode statuses = (MappingNode) responses.getValueNode();
      return Optional.of(statuses.getValue().getFirst().getKeyNode()).filter(ScalarNode.class::isInstance)
            .map(ScalarNode.class::cast).flatMap(sibling -> lastLine(statuses.getValue().getLast(), text)
                  .filter(text::holds).map(after -> insertion(responses, sibling, after, response)));
   }

   private static Insertion insertion(NodeTuple responses, ScalarNode sibling, int after, AddedResponse response) {
      int indent = sibling.getStartMark().getColumn();
      int step = indent - responses.getKeyNode().getStartMark().getColumn();
      String key = quoted(response.status(), sibling.getScalarStyle());
      return new Insertion(after, List.of(" ".repeat(indent) + key + ":",
            " ".repeat(indent + step) + "description: " + response.description()));
   }

   private static String quoted(String status, DumperOptions.ScalarStyle style) {
      return switch (style) {
         case SINGLE_QUOTED -> "'" + status + "'";
         case DOUBLE_QUOTED -> "\"" + status + "\"";
         default -> status;
      };
   }

   /**
    * The last line holding this entry's text: an alias written on the line of its
    * key ends there (its node is the anchor's, written elsewhere), and an alias
    * written on another line is refused; a block collection ends with its last
    * entry, a scalar or a flow collection with its last character.
    */
   static Optional<Integer> lastLine(NodeTuple entry, TextLines text) {
      if (!written(entry)) {
         Mark key = entry.getKeyNode().getEndMark();
         return Optional.of(key.getLine()).filter(line -> text.aliasAfter(key));
      }
      return lastLine(entry.getValueNode(), text);
   }

   static Optional<Integer> lastLine(Node node, TextLines text) {
      if (node instanceof MappingNode mapping && mapping.getFlowStyle() == DumperOptions.FlowStyle.BLOCK
            && !mapping.getValue().isEmpty()) {
         return lastLine(mapping.getValue().getLast(), text);
      }
      if (node instanceof SequenceNode sequence && sequence.getFlowStyle() == DumperOptions.FlowStyle.BLOCK
            && !sequence.getValue().isEmpty()) {
         return lastItem(sequence).flatMap(item -> lastLine(item, text));
      }
      Mark end = node.getEndMark();
      return Optional.of(
            end.getColumn() == 0 && end.getLine() > node.getStartMark().getLine() ? end.getLine() - 1 : end.getLine());
   }

   /** The last item of a block sequence, unless it is an alias. */
   private static Optional<Node> lastItem(SequenceNode sequence) {
      List<Node> items = sequence.getValue();
      int floor = items.size() > 1
            ? items.get(items.size() - 2).getEndMark().getIndex()
            : sequence.getStartMark().getIndex();
      return Optional.of(items.getLast()).filter(item -> item.getStartMark().getIndex() >= floor);
   }

   /**
    * Whether this entry's value is written after its key: SnakeYAML gives an alias
    * the node of its anchor, which starts before.
    */
   static boolean written(NodeTuple entry) {
      return entry.getValueNode().getStartMark().getIndex() >= entry.getKeyNode().getEndMark().getIndex();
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

   static Optional<NodeTuple> entry(MappingNode mapping, String key) {
      return mapping.getValue().stream().filter(tuple -> key.equals(scalar(tuple.getKeyNode()).orElse(""))).findFirst()
            .filter(YamlContractEditor::written);
   }

   static Optional<MappingNode> mapping(Node node) {
      return Optional.ofNullable(node).filter(MappingNode.class::isInstance).map(MappingNode.class::cast);
   }

   static Optional<String> scalar(Node node) {
      return Optional.ofNullable(node).filter(ScalarNode.class::isInstance).map(ScalarNode.class::cast)
            .map(ScalarNode::getValue);
   }

   /** The text of one line from one column to another, replaced. */
   record Replacement(int line, int start, int end, String text) {
   }

   /**
    * A change of whole lines, applied from the last line up: lines inserted after
    * a line, or a line removed; at the same line, an insertion before a removal.
    */
   sealed interface LineChange permits Insertion, Removal {
      int line();

      int order();

      /** How deep the change is nested: the indentation of its first line. */
      int depth();

      void applyTo(TextLines text);
   }

   /** Lines inserted after a line. */
   record Insertion(int after, List<String> lines) implements LineChange {
      @Override
      public int line() {
         return after;
      }

      @Override
      public int order() {
         return 1;
      }

      @Override
      public int depth() {
         String first = lines.getFirst();
         return first.length() - first.stripLeading().length();
      }

      @Override
      public void applyTo(TextLines text) {
         text.insert(this);
      }
   }

   /** A line removed, with its line ending. */
   record Removal(int line) implements LineChange {
      @Override
      public int order() {
         return 0;
      }

      @Override
      public int depth() {
         return 0;
      }

      @Override
      public void applyTo(TextLines text) {
         text.remove(line);
      }
   }

   /**
    * A text as its lines and the line ending of each, so that it is joined again
    * byte for byte; the last line has no ending when the text has no final one.
    */
   static final class TextLines {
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

      /**
       * The span of a one-line value, where the target is replaced, quotes kept; none
       * when the marks fall outside the text.
       */
      Optional<Replacement> replacement(Mark start, Mark end, String target, String corrected) {
         try {
            String line = lines.get(start.getLine());
            int from = line.offsetByCodePoints(0, start.getColumn());
            int to = line.offsetByCodePoints(0, end.getColumn());
            String written = line.substring(from, to);
            return Optional.of(written.indexOf(target)).filter(at -> at >= 0)
                  .map(at -> new Replacement(start.getLine(), from, to, written.replace(target, corrected)));
         } catch (IndexOutOfBoundsException outside) {
            return Optional.empty();
         }
      }

      /** Whether the text has that line. */
      boolean holds(int line) {
         return line >= 0 && line < lines.size();
      }

      /** Whether an alias {@code *name} follows that key on its line. */
      boolean aliasAfter(Mark key) {
         try {
            String line = lines.get(key.getLine());
            String rest = line.substring(line.offsetByCodePoints(0, key.getColumn())).stripLeading();
            return rest.startsWith(":") && rest.substring(1).stripLeading().startsWith("*");
         } catch (IndexOutOfBoundsException outside) {
            return false;
         }
      }

      void replace(Replacement replacement) {
         String line = lines.get(replacement.line());
         lines.set(replacement.line(),
               line.substring(0, replacement.start()) + replacement.text() + line.substring(replacement.end()));
      }

      /** The line at that index, none outside the text. */
      Optional<String> line(int index) {
         return Optional.of(index).filter(this::holds).map(lines::get);
      }

      void remove(int line) {
         lines.remove(line);
         endings.remove(line);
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
