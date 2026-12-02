package io.github.qa.foundry.infrastructure.checks;

import com.fasterxml.jackson.databind.JsonNode;
import com.networknt.schema.path.NodePath;
import java.util.List;
import java.util.regex.Matcher;
import java.util.regex.Pattern;
import java.util.stream.IntStream;

/**
 * Where an edited value sits in an example (E5.5): its root, the request or
 * response body ({@code request.body}) or one parameter
 * ({@code request.parameters.name}), and the names and indexes inside that root
 * ({@code customer.email}, {@code tags[0]}).
 */
record ValuePlace(List<String> root, List<String> inside) {
   private static final Pattern SEGMENT = Pattern.compile("([^.\\[\\]]+)|\\[(\\d+)]");
   private static final String PARAMETERS = "parameters";

   /** The place a path names; null when it names no body member nor parameter. */
   static ValuePlace of(String path) {
      Matcher matcher = SEGMENT.matcher(path);
      List<String> segments = matcher.results()
            .map(segment -> segment.group(1) != null ? segment.group(1) : "[" + segment.group(2)).toList();
      int rootSize = segments.size() > 1 && segments.get(1).equals(PARAMETERS) ? 3 : 2;
      if (segments.size() < rootSize) {
         return null;
      }
      return new ValuePlace(segments.subList(0, rootSize), segments.subList(rootSize, segments.size()));
   }

   /**
    * {@code request.body}, {@code response.body} or {@code request.parameters}.
    */
   String kind() {
      return root.get(0) + "." + root.get(1);
   }

   /** The parameter's name, for a parameter root. */
   String parameter() {
      return root.get(root.size() - 1);
   }

   /**
    * Whether the edited value is the root itself: a parameter, or a whole body.
    */
   boolean isRoot() {
      return inside.isEmpty();
   }

   /** The name of the edited member, for a value inside its root. */
   String member() {
      return inside.get(inside.size() - 1);
   }

   /** Whether a location of the validator lies at the edited value or under it. */
   boolean holds(NodePath location) {
      return location.getNameCount() >= inside.size()
            && IntStream.range(0, inside.size()).allMatch(index -> same(location, index, inside.get(index)));
   }

   /**
    * Whether a location of the validator is the object that holds the edited
    * member.
    */
   boolean isParentOf(NodePath location) {
      return !isRoot() && location.getNameCount() == inside.size() - 1
            && IntStream.range(0, inside.size() - 1).allMatch(index -> same(location, index, inside.get(index)));
   }

   /**
    * The location below the edited value, as a path ({@code email},
    * {@code [0].name}).
    */
   String below(NodePath location) {
      StringBuilder text = new StringBuilder();
      IntStream.range(inside.size(), location.getNameCount()).forEach(index -> {
         Object element = location.getElement(index);
         text.append(
               element instanceof Integer position ? "[" + position + "]" : (text.isEmpty() ? "" : ".") + element);
      });
      return text.toString();
   }

   /**
    * The example's root node of this place, a missing node when the example has
    * none.
    */
   JsonNode rootOf(JsonNode example) {
      JsonNode node = example;
      for (String segment : root) {
         node = node.path(segment);
      }
      return node;
   }

   private static boolean same(NodePath location, int index, String segment) {
      Object element = location.getElement(index);
      return segment.startsWith("[")
            ? element instanceof Integer position && position == Integer.parseInt(segment.substring(1))
            : segment.equals(String.valueOf(element));
   }
}
