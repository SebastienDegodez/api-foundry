package io.github.qa.foundry.domain.design;

/**
 * A correlation header whose name is not 1 to 64 letters, digits, {@code -},
 * {@code _} or {@code .} (§14 H9): no session can be read by it.
 */
public final class CorrelationHeaderInvalid extends IllegalArgumentException {
   public CorrelationHeaderInvalid() {
      super("A correlation header is named by 1 to 64 letters, digits, '-', '_' or '.'");
   }
}
