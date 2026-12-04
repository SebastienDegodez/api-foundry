package io.github.qa.foundry.domain.design;

/**
 * Where a lifecycle starts and the transitions its examples describe (E3.5).
 */
public record LifecycleGraph(LifecycleStarts starts, DescribedTransitions transitions) {
   /** Its paths, found within the bounds of {@link PathSearch}. */
   LifecyclePaths paths() {
      return new PathSearch(transitions).from(starts);
   }
}
