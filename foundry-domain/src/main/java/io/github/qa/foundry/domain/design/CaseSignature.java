package io.github.qa.foundry.domain.design;

/**
 * What makes a class of observed calls of one operation (E2.16): the shape of
 * their response and the partition of each field the contract declares.
 */
record CaseSignature(ResponseShape response, FieldPartitions partitions) {
}
