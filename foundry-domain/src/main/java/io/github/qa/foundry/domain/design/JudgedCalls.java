package io.github.qa.foundry.domain.design;

import java.util.HashMap;
import java.util.Map;

/**
 * The calls of an operation each scope could be judged on (E2.9): all of them
 * ({@link DivergencePlace#calls()}), those of a status, those that carried a
 * side's body as a JSON object; and what was not read.
 */
final class JudgedCalls {
   private final Map<String, Integer> scopes = new HashMap<>();
   private final UnreadCounts unread = new UnreadCounts();

   void judge(String scope) {
      scopes.merge(scope, 1, Integer::sum);
   }

   int of(String scope) {
      return scopes.getOrDefault(scope, 0);
   }

   UnreadCounts unread() {
      return unread;
   }
}
