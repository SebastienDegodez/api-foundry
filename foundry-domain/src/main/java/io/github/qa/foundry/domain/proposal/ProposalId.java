package io.github.qa.foundry.domain.proposal;

/** Typed identifier of a proposal, created by the caller (E1.5). */
public record ProposalId(String value) {
   private static final int SHORT_LENGTH = 8;

   /**
    * Its first eight letters and digits ({@code 7f3a9c2e} for a UUID): what names
    * its pull request branch.
    */
   String shortForm() {
      String letters = value.replaceAll("[^A-Za-z0-9]", "");
      return letters.substring(0, Math.min(SHORT_LENGTH, letters.length()));
   }
}
