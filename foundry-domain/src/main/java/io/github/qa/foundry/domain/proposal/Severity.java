package io.github.qa.foundry.domain.proposal;

/**
 * How a change affects the consumers of the API (E1.20): from the submission
 * until the compatibility classification of E1.14 exists.
 */
public enum Severity {
   BREAKING, COMPATIBLE
}
