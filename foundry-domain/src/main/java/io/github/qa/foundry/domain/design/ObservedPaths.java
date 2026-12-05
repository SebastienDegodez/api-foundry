package io.github.qa.foundry.domain.design;

import java.util.HashMap;
import java.util.LinkedHashMap;
import java.util.Map;
import java.util.List;
import java.util.function.Function;
import java.util.stream.Collectors;
import java.util.stream.Stream;

/** The paths a team space observed, one per call, in arrival order (E2.8). */
public final class ObservedPaths {
   private final List<ObservedPath> paths;

   public ObservedPaths(List<ObservedPath> paths) {
      this.paths = List.copyOf(paths);
   }

   /**
    * The paths grouped by the pattern {@code path.naming v2} proposes for them
    * once the decisions apply, in the order the first path of each arrived (E2.8,
    * E2.12).
    */
   public List<PathPatternGroup> grouped(PathNamingV2 naming, PathDecisions decisions) {
      Function<ObservedPath, PathPattern> proposals = naming.proposals(this);
      return paths.stream().map(path -> new DecidedPath(decisions.decide(proposals.apply(path), path), path))
            .collect(Collectors.groupingBy(decided -> decided.pattern().pattern().text(), LinkedHashMap::new,
                  Collectors.toList()))
            .values().stream().map(ObservedPaths::group).toList();
   }

   /**
    * The decided pattern of each of these paths: the pattern
    * {@code path.naming v2} proposes for it once the decisions apply, each
    * distinct path decided once (E2.8, E2.12).
    */
   public Function<ObservedPath, DecidedPattern> decided(PathNamingV2 naming, PathDecisions decisions) {
      Function<ObservedPath, PathPattern> proposals = naming.proposals(this);
      Map<ObservedPath, DecidedPattern> decided = new HashMap<>();
      return path -> decided.computeIfAbsent(path, observed -> decisions.decide(proposals.apply(observed), observed));
   }

   private static PathPatternGroup group(List<DecidedPath> decided) {
      return new PathPatternGroup(decided.getFirst().pattern(),
            new ObservedPaths(decided.stream().map(DecidedPath::path).toList()));
   }

   int count() {
      return paths.size();
   }

   Stream<ObservedPath> stream() {
      return paths.stream();
   }

   /** One observed path and the pattern it takes. */
   private record DecidedPath(DecidedPattern pattern, ObservedPath path) {
   }
}
