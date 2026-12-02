package io.github.qa.foundry.domain.proposal;

/**
 * One constraint of the contract an edited value breaks (E5.5): its reason and
 * its detail as text, the allowed values of an enum ({@code S, M, L}), the
 * expected type ({@code number}) or the bound ({@code 0.01}); empty when the
 * reason says it all.
 */
public record ConformanceFinding(ConformanceReason reason, FindingDetail detail) {
   /** The finding of that reason with that detail; none given is empty. */
   public ConformanceFinding(ConformanceReason reason, String detail) {
      this(reason, new FindingDetail(detail == null ? "" : detail));
   }
}
