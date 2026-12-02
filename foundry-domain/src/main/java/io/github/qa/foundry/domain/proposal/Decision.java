package io.github.qa.foundry.domain.proposal;

/**
 * The state of a review item under human decision (E1.5, E1.13): pending until
 * a person accepts or rejects it; what the journal records is a
 * {@link VerdictKind}.
 */
public enum Decision {
   PENDING, ACCEPTED, REJECTED
}
