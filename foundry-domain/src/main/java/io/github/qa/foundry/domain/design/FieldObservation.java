package io.github.qa.foundry.domain.design;

/** What was observed of a field: its presence and its types. */
public record FieldObservation(Presence presence, KindShares shares) {
}
