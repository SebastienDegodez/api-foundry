package io.github.qa.foundry.domain.teamcontext;

/** The file name of a team dictionary: {@code iban-fr.csv} (PRD §10). */
public record DictionaryName(String value) {
   public DictionaryName {
      if (value == null || value.isBlank()) {
         throw new IllegalArgumentException("A dictionary has a name");
      }
   }
}
