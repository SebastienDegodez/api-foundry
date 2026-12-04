package io.github.qa.foundry.domain.design;

import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;

/**
 * The starts of one lifecycle, in contract order, each state once: the first
 * example answering it wins (E3.5).
 */
public record LifecycleStarts(List<LifecycleStart> starts) {
   public LifecycleStarts {
      Map<String, LifecycleStart> distinct = new LinkedHashMap<>();
      starts.forEach(start -> distinct.putIfAbsent(start.state(), start));
      starts = List.copyOf(distinct.values());
   }
}
