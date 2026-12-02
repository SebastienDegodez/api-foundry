package io.github.qa.foundry.domain.proposal;

import java.util.Objects;

/**
 * Where a document is: a file path, the contract's name, or a part of the pull
 * request.
 */
public record DocumentPath(String value) {
   public DocumentPath {
      Objects.requireNonNull(value, "path");
   }
}
