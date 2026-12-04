package io.github.qa.foundry.domain.design;

import java.util.List;

/**
 * The paths of one lifecycle (E3.5), and the {@code path} omission when a bound
 * stopped their search.
 */
public record LifecyclePaths(List<LifecyclePath> paths, WorkflowOmission omission) {
   public LifecyclePaths {
      paths = List.copyOf(paths);
   }
}
