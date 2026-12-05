package io.github.qa.foundry.domain.proposal;

import java.util.Objects;

/** The address of a pull request on its forge, as the forge gave it (E1.5). */
public record PullRequestAddress(String value) {
   public PullRequestAddress {
      Objects.requireNonNull(value, "address");
   }
}
