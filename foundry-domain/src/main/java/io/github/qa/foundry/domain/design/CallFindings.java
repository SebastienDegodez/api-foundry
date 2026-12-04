package io.github.qa.foundry.domain.design;

import java.util.LinkedHashMap;
import java.util.List;
import java.util.SequencedMap;

/**
 * What the comparison of one call found, in the order it found it, at most one
 * finding of each divergence so that a divergence never counts a call twice,
 * and what it could judge (E2.9).
 */
final class CallFindings {
   private final SequencedMap<DivergenceKey, FindingDetail> findings = new LinkedHashMap<>();
   private final CallScopes scopes = new CallScopes();

   void found(DivergenceKey key, FindingDetail detail) {
      findings.putIfAbsent(key, detail);
   }

   void judge(String scope) {
      scopes.judge(scope);
   }

   void unnamed(int count) {
      scopes.unnamed(count);
   }

   /** A body of the call not read. */
   void unread() {
      scopes.unread();
   }

   /** What a part of the same call, read in full, found. */
   void keep(CallFindings part) {
      part.findings.forEach(this::found);
      scopes.keep(part.scopes);
   }

   List<Finding> findings() {
      return findings.entrySet().stream().map(found -> new Finding(found.getKey(), found.getValue())).toList();
   }

   CallScopes scopes() {
      return scopes;
   }
}
