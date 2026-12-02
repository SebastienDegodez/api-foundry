package io.github.qa.foundry.domain.proposal;

import java.util.Objects;

/** The text of a document, as written. */
public record DocumentText(String value) {
   public DocumentText {
      Objects.requireNonNull(value, "text");
   }
}
