package io.github.qa.foundry.domain.design;

/**
 * What one operation of a consolidation may spend (§11 Données, cost): at most
 * {@value #PLACES} places, each a field of the document, and
 * {@value #CHARACTERS} characters of body text read; each operation has its
 * own, so that one operation never starves the next, within the places of the
 * whole document ({@link DocumentBudget}). What goes beyond is not added, never
 * refused, and counted in the {@link Omissions} of the consolidation.
 */
final class InferenceBudget {
   static final int PLACES = 400;
   static final long CHARACTERS = 2L * 1_048_576;

   private final Allowance allowance;
   private final DocumentBudget document;

   InferenceBudget(DocumentBudget document) {
      this.allowance = new Allowance(PLACES, CHARACTERS);
      this.document = document;
   }

   /**
    * Takes one place of the operation and of the document, when one is left; else
    * the field is counted omitted.
    */
   boolean place() {
      boolean left = allowance.place() && document.place();
      omit(Omission.FIELD, left ? 0 : 1);
      return left;
   }

   /**
    * Takes the characters of a body, when that many are left; else it is counted
    * unread.
    */
   boolean read(String body) {
      boolean left = allowance.read(body);
      omit(Omission.BODY, left ? 0 : 1);
      return left;
   }

   void omit(Omission omission, int count) {
      document.omit(omission, count);
   }
}
