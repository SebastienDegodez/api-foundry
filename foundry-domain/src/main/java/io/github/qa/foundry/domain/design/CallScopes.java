package io.github.qa.foundry.domain.design;

import java.util.LinkedHashSet;
import java.util.Set;

/**
 * What one call could be judged on (E2.9): the scopes it counts in, its status
 * or the body of a side, and the names it carries that are never listed.
 */
final class CallScopes {
   private final Set<String> judged = new LinkedHashSet<>();
   private int unnamed;

   void judge(String scope) {
      judged.add(scope);
   }

   void unnamed(int count) {
      unnamed += count;
   }

   Set<String> judged() {
      return Set.copyOf(judged);
   }

   int unnamed() {
      return unnamed;
   }
}
