package io.github.qa.foundry.domain.design;

/**
 * A query parameter the calls of an operation carried and the operation does
 * not declare: the calls that carried it, of the calls of the operation
 * (E2.18).
 */
public record UndocumentedParameter(ParameterKey key, Presence presence) {
}
