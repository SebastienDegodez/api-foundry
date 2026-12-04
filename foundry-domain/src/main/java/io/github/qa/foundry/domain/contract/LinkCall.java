package io.github.qa.foundry.domain.contract;

import java.util.SequencedMap;

/**
 * What a link calls: the {@code operationId} of the operation it leads to and
 * the runtime expression of each of its parameters, in order.
 */
public record LinkCall(String operation, SequencedMap<String, String> parameters) {
}
