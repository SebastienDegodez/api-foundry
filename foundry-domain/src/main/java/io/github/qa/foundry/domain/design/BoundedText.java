package io.github.qa.foundry.domain.design;

/**
 * A step's text read by a regular expression within a budget of character
 * reads: past it, the match is abandoned ({@link PatternBudgetSpent}), so that
 * a hostile pattern or step never backtracks for long.
 */
final class BoundedText implements CharSequence {
   static final int BUDGET = 20_000;

   private final String text;
   private int reads;

   BoundedText(String text) {
      this.text = text;
   }

   @Override
   public int length() {
      return text.length();
   }

   @Override
   public char charAt(int index) {
      reads++;
      if (reads > BUDGET) {
         throw new PatternBudgetSpent();
      }
      return text.charAt(index);
   }

   @Override
   public CharSequence subSequence(int start, int end) {
      return text.substring(start, end);
   }

   @Override
   public String toString() {
      return text;
   }
}
