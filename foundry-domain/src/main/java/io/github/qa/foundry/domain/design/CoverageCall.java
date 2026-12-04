package io.github.qa.foundry.domain.design;

/** One call an API may take, and whether its flow is bound to that API. */
public record CoverageCall(ObservedCall call, CallAttachment attachment) {
   boolean bound() {
      return attachment == CallAttachment.BOUND;
   }
}
