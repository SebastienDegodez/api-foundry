package io.github.qa.foundry.domain.design;

import java.util.regex.Pattern;

/**
 * Whether an observed value would be read as a formula by a spreadsheet that
 * opens a CSV dictionary (E4.7, §11 Données): it begins with {@code =},
 * {@code +}, {@code -} or {@code @} and is not a number ({@code -12.5} is one).
 */
final class FormulaValues {
   private static final Pattern FORMULA = Pattern.compile("[=+\\-@].*", Pattern.DOTALL);
   private static final Pattern NUMBER = Pattern.compile("[+-]?\\d+(?:\\.\\d+)?(?:[eE][+-]?\\d+)?");

   private FormulaValues() {
   }

   static boolean holds(String value) {
      return FORMULA.matcher(value).matches() && !NUMBER.matcher(value).matches();
   }
}
