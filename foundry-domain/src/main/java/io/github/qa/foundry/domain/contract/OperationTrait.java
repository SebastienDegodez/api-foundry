package io.github.qa.foundry.domain.contract;

/**
 * What a contract writes of one operation, beyond its responses, that the
 * security rules read (E1.18): no security requirement applies to it, it is
 * declared public on purpose (its own {@code security: []}, always with
 * unsecured), a path parameter is an integer identifier, its method changes
 * state ({@code POST}, {@code PUT}, {@code PATCH}, {@code DELETE}).
 */
public enum OperationTrait {
   UNSECURED, PUBLIC, NUMERIC_IDENTIFIER, CHANGES_STATE
}
