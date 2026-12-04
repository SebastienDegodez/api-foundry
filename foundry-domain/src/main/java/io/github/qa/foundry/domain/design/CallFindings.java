package io.github.qa.foundry.domain.design;

import java.util.ArrayList;
import java.util.List;

/**
 * What the comparison of one call found, in the order it found it, and what it
 * could judge; kept only once the whole call is read (E2.9).
 */
final class CallFindings {
   private final List<Finding> findings = new ArrayList<>();
   private final CallScopes scopes = new CallScopes();

   void found(DivergenceKey key, FindingDetail detail) {
      findings.add(new Finding(key, detail));
   }

   void judge(String scope) {
      scopes.judge(scope);
   }

   void unnamed(int count) {
      scopes.unnamed(count);
   }

   List<Finding> findings() {
      return List.copyOf(findings);
   }

   CallScopes scopes() {
      return scopes;
   }
}
