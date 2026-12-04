package io.github.qa.foundry.domain.design;

/**
 * The sessions that start with the same operation (E3.1): the sequence most of
 * them follow, proposed as a workflow, and the others.
 */
public record Journey(ObservedSequence proposed, JourneyVariants variants) {
   /**
    * Whether no session of its proposed sequence carries the header, only trace
    * ids correlate them: a trace covers one call and its sub-calls, the workflow
    * needs review (§14 H9).
    */
   public boolean needsReview() {
      return proposed.tally().header() == 0;
   }
}
