package io.github.qa.foundry.domain.contract;

/**
 * What a declared response says of its body (E1.9): none, a body without
 * example, or a body whose media type carries an {@code example} or
 * {@code examples} (what Microcks mocks with).
 */
public enum ResponseBody {
   NONE, WITHOUT_EXAMPLE, WITH_EXAMPLE
}
