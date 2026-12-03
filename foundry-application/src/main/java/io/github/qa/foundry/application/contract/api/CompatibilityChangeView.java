package io.github.qa.foundry.application.contract.api;

import java.util.List;

/**
 * Published language: one change of a proposed contract (E1.14), its operation
 * ({@code POST /orders}), its part ({@code request}, the response status, or
 * empty for the operation itself), its location under that part ({@code body},
 * {@code customer}, {@code email}), its kind ({@code enum-value}), its value
 * ({@code PAID}), its sign ({@code removed}) and its verdict
 * ({@code breaking}).
 */
public record CompatibilityChangeView(String operation, String part, List<String> location, String kind, String value,
      String sign, String verdict) {
   public CompatibilityChangeView {
      location = List.copyOf(location);
   }
}
