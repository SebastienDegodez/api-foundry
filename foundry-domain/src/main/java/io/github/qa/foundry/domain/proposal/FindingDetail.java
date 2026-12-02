package io.github.qa.foundry.domain.proposal;

import java.util.Objects;

/**
 * What a check names in what it found: the unknown property, the operation key,
 * the kind of secret, the parser's message; empty when there is nothing to
 * name.
 */
public record FindingDetail(String value) {
   public FindingDetail {
      Objects.requireNonNull(value, "detail");
   }
}
