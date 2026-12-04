package io.github.qa.foundry.domain.design;

/**
 * What a call tells of its class (E2.16): its key, and the notes
 * {@code OutsideContract} of the fields whose value the contract does not
 * allow, which its candidate carries.
 */
record CaseReading(CaseKey key, ValueTraces outside) {
}
