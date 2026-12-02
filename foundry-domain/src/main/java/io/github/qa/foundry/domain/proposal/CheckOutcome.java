package io.github.qa.foundry.domain.proposal;

/**
 * The outcome of one check: failed when a finding fails, flagged when its
 * findings only flag, passed otherwise (E1.10).
 */
public enum CheckOutcome {
   PASSED, FLAGGED, FAILED
}
