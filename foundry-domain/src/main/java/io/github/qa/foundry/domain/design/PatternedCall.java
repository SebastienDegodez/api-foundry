package io.github.qa.foundry.domain.design;

/** A call of a flow and the pattern its path takes once decided (E2.12). */
public record PatternedCall(DecidedPattern pattern, ObservedCall call) {
   TrafficOperation operation() {
      return new TrafficOperation(call.target().method(), pattern.pattern());
   }

   /** Whether a person confirmed or corrected its pattern. */
   boolean decided() {
      return pattern.status() != PatternStatus.PROPOSED;
   }
}
