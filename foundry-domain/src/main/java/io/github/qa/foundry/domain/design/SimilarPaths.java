package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Optional;
import java.util.stream.IntStream;

/**
 * The observed paths of one shape that no contract names (E2.8): they share one
 * pattern, each variable place named from the values all of them took.
 */
final class SimilarPaths {
   private final List<PathSegments> paths;
   private final NamePlaces places;

   SimilarPaths(List<PathSegments> paths, NamePlaces places) {
      this.paths = List.copyOf(paths);
      this.places = places;
   }

   /**
    * Their pattern: each variable place named after the first dictionary holding
    * one of its values, else after the word before it; the fixed segments as they
    * are.
    */
   PathPattern named(NamingDictionaries dictionaries) {
      return new PathPattern(
            IntStream.range(0, first().count()).mapToObj(index -> segmentAt(index, dictionaries)).toList())
            .withDistinctNames();
   }

   private PatternSegment segmentAt(int index, NamingDictionaries dictionaries) {
      PathSegment segment = first().at(index);
      return Optional.of(segment).filter(variable -> places.variable(first(), index))
            .map(variable -> parameterAt(index, dictionaries)).orElseGet(() -> new FixedSegment(segment));
   }

   private PatternSegment parameterAt(int index, NamingDictionaries dictionaries) {
      return dictionaries.nameOf(paths.stream().map(path -> path.at(index)).toList())
            .orElseGet(() -> first().namedAfterWordBefore(index));
   }

   private PathSegments first() {
      return paths.getFirst();
   }
}
