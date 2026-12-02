package io.github.qa.foundry.domain.proposal;

/**
 * One constraint of the contract an edited value breaks (E5.5): its reason and
 * its {@link ConformanceDetail}, what the schema allows and where under the
 * value.
 */
public record ConformanceFinding(ConformanceReason reason, ConformanceDetail detail) {
   /**
    * The finding of that reason at the edited value itself; none given is empty.
    */
   public ConformanceFinding(ConformanceReason reason, String allowed) {
      this(reason, new ConformanceDetail(allowed, ""));
   }

   /** The finding of that reason at that location under the edited value. */
   public ConformanceFinding(ConformanceReason reason, String allowed, String location) {
      this(reason, new ConformanceDetail(allowed, location));
   }
}
