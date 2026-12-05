package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Optional;
import java.util.stream.Collectors;
import java.util.stream.IntStream;

/**
 * The segments of an observed path, in order: a first-class collection (E2.8).
 */
final class PathSegments {
   private static final String SEPARATOR = "/";
   private static final String ANY = "{}";

   private final List<PathSegment> segments;

   PathSegments(List<PathSegment> segments) {
      this.segments = List.copyOf(segments);
   }

   int count() {
      return segments.size();
   }

   PathSegment at(int index) {
      return segments.get(index);
   }

   /**
    * The path with each variable segment written {@code {}}: the paths of one
    * shape share their pattern unless a contract names them.
    */
   String shape() {
      return segments.stream().map(
            segment -> Optional.of(segment).filter(PathSegment::variable).map(variable -> ANY).orElse(segment.text()))
            .collect(Collectors.joining(SEPARATOR));
   }

   /** Its shape with the segment at that index also written {@code {}}. */
   String shapeWith(int index) {
      return IntStream.range(0, count())
            .mapToObj(position -> position == index || at(position).variable() ? ANY : at(position).text())
            .collect(Collectors.joining(SEPARATOR));
   }

   /**
    * The segment at that index named after the nearest word before it
    * ({@code carts} → {@code cartId}), {@code id} with none.
    */
   NamedSegment namedAfterWordBefore(int index) {
      return IntStream.iterate(index - 1, position -> position >= 0, position -> position - 1).mapToObj(segments::get)
            .filter(PathSegment::word).findFirst()
            .map(word -> new NamedSegment(ParameterName.after(word), NamingOrigin.previousSegment(word.text())))
            .orElseGet(() -> new NamedSegment(ParameterName.IDENTIFIER, NamingOrigin.previousSegment("")));
   }
}
