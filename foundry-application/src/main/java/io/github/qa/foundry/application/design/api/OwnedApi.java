package io.github.qa.foundry.application.design.api;

import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.ApiOwner;
import java.util.List;

/**
 * Published language: one API Microcks imported, the team spaces it belongs to
 * (none: common) and its Microcks labels, which only filter (API ownership
 * rule, E1.1).
 */
public record OwnedApi(ApiIdentity api, ApiOwner owner, List<String> labels) {
   public OwnedApi {
      labels = List.copyOf(labels);
   }
}
