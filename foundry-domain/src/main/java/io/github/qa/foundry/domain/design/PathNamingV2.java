package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.AlgorithmRef;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.function.Function;
import java.util.stream.Collectors;

/**
 * {@code path.naming v2} (E2.8, PRD §8): the pattern of each observed path, its
 * variable part named after the contract, else the team's dictionary, else the
 * word before it, never generically. A path a contract template fits takes that
 * template; the other paths of one shape (their variable segments, those
 * holding a digit and not a version, set aside) share one pattern; so do paths
 * otherwise alike whose word at one place, never the last, takes at least three
 * distinct words ({@link NamePlaces}). Pure and deterministic.
 */
public final class PathNamingV2 {
   public static final AlgorithmRef REFERENCE = new AlgorithmRef("path.naming", 2);

   private final ContractPathTemplates templates;
   private final NamingDictionaries dictionaries;

   public PathNamingV2(ContractPathTemplates templates, NamingDictionaries dictionaries) {
      this.templates = templates;
      this.dictionaries = dictionaries;
   }

   /** The pattern proposed for each of these paths. */
   Function<ObservedPath, PathPattern> proposals(ObservedPaths paths) {
      List<PathSegments> unnamed = paths.stream().filter(path -> templates.fitting(path).isEmpty())
            .map(ObservedPath::segments).toList();
      NamePlaces places = NamePlaces.of(unnamed);
      Map<String, PathPattern> shapes = unnamed.stream()
            .collect(Collectors.groupingBy(places::shape, LinkedHashMap::new, Collectors.toList())).entrySet().stream()
            .collect(Collectors.toMap(Map.Entry::getKey,
                  shape -> new SimilarPaths(shape.getValue(), places).named(dictionaries)));
      return path -> templates.fitting(path).orElseGet(() -> shapes.get(places.shape(path.segments())));
   }
}
