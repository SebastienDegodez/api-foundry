package io.github.qa.foundry.domain.design;

/** One observed call and its trail, compared with its contract (E2.9). */
public record ComparedCall(ObservedCall call, CallTrail trail) {
}
