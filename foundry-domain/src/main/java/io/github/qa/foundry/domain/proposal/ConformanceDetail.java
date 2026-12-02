package io.github.qa.foundry.domain.proposal;

/**
 * What a conformance finding names (E5.5): what the schema allows
 * ({@code S, M, L}, {@code number}, {@code 0.01}) and where under the edited
 * value the constraint broke ({@code email}, for an object typed as JSON); each
 * empty when there is nothing to name. The entry point words both.
 */
public record ConformanceDetail(FindingDetail allowed, FindingDetail location) {
   /** What the schema allows, at that location under the edited value. */
   public ConformanceDetail(String allowed, String location) {
      this(new FindingDetail(allowed == null ? "" : allowed), new FindingDetail(location == null ? "" : location));
   }
}
