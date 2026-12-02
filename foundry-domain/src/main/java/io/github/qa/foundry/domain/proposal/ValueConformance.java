package io.github.qa.foundry.domain.proposal;

/**
 * Holds an edited value against the schema of the contract a proposal is
 * designed from (E5.5). The domain sees the contract as text; an adapter knows
 * its format.
 */
@FunctionalInterface
public interface ValueConformance {
   /**
    * What the schema says of that value at that path of the example of that item:
    * the constraints it breaks, none when it conforms.
    */
   ConformanceFindings judge(ProposedDelivery delivery, ReviewItemKey key, ValueEdit edit);
}
