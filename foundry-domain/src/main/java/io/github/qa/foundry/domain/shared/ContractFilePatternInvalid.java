package io.github.qa.foundry.domain.shared;

/**
 * Refusal of a pattern of contract files that is blank or not a glob (E5.6):
 * names the text read; the entry point picks the message.
 */
public final class ContractFilePatternInvalid extends RuntimeException {
   private final String text;

   public ContractFilePatternInvalid(String text) {
      super("ContractFilePatternInvalid");
      this.text = text;
   }

   public String text() {
      return text;
   }
}
