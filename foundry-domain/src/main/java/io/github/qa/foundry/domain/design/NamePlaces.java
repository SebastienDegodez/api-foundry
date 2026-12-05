package io.github.qa.foundry.domain.design;

import java.util.HashMap;
import java.util.HashSet;
import java.util.List;
import java.util.Map;
import java.util.OptionalInt;
import java.util.Set;
import java.util.stream.Collectors;
import java.util.stream.IntStream;

/**
 * The places where a word, not only a segment holding a digit, is a value
 * (E2.8): paths otherwise alike whose segment at one place, never the last,
 * takes at least {@value #DISTINCT_WORDS} distinct words
 * ({@code /users/alice/profile}, {@code /users/bob/profile},
 * {@code /users/carol/profile}) share one pattern, that place variable, so that
 * a name such as {@code alice} is never a fixed segment of a proposed pattern.
 */
final class NamePlaces {
   static final int DISTINCT_WORDS = 3;

   private final Set<String> shapes;

   private NamePlaces(Set<String> shapes) {
      this.shapes = Set.copyOf(shapes);
   }

   /** The places these paths show. */
   static NamePlaces of(List<PathSegments> paths) {
      Map<String, Set<String>> words = new HashMap<>();
      paths.forEach(path -> wordPlaces(path).forEach(index -> {
         Set<String> seen = words.computeIfAbsent(path.shapeWith(index), shape -> new HashSet<>());
         if (seen.size() < DISTINCT_WORDS) {
            seen.add(path.at(index).text());
         }
      }));
      return new NamePlaces(words.entrySet().stream().filter(entry -> entry.getValue().size() >= DISTINCT_WORDS)
            .map(Map.Entry::getKey).collect(Collectors.toSet()));
   }

   /** The shape the path shares its pattern with. */
   String shape(PathSegments path) {
      OptionalInt place = place(path);
      return place.isPresent() ? path.shapeWith(place.getAsInt()) : path.shape();
   }

   /** Whether the segment at that index is a value of the path. */
   boolean variable(PathSegments path, int index) {
      return path.at(index).variable() || place(path).equals(OptionalInt.of(index));
   }

   private OptionalInt place(PathSegments path) {
      return wordPlaces(path).filter(index -> shapes.contains(path.shapeWith(index))).findFirst();
   }

   private static IntStream wordPlaces(PathSegments path) {
      return IntStream.range(0, Math.max(0, path.count() - 1)).filter(index -> path.at(index).word());
   }
}
