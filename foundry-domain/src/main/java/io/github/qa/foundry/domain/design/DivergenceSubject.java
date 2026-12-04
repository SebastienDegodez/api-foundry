package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.ApiIdentity;

/** What a decision is about: one divergence of one API (E2.10). */
public record DivergenceSubject(ApiIdentity api, DivergencePoint point) {
   /** The rule of the divergence. */
   public DivergenceRule rule() {
      return point.key().rule();
   }
}
