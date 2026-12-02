package io.github.qa.foundry.domain.proposal;

import java.util.List;

/**
 * What a submission could not cover, in submission order; empty when it covers
 * everything (E1.2, E5.2).
 */
public record CoverageReport(List<CoverageGap> gaps) {
   public CoverageReport {
      gaps = List.copyOf(gaps);
   }

   public static CoverageReport none() {
      return new CoverageReport(List.of());
   }
}
