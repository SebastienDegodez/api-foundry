package io.github.qa.foundry.domain.design;

import java.util.regex.Pattern;

/**
 * Whether a text taken from a hostile contract or feature may be written into a
 * workflow document: not too long, no control character or quote, not shaped
 * like a secret, not reading as a value (§11 Données).
 */
final class SafeName {
   private static final Pattern UNWRITABLE = Pattern.compile("[\\p{Cntrl}'\"\\\\]");

   private SafeName() {
   }

   static boolean writable(String text) {
      return writable(text, NamedValue.LONGEST);
   }

   static boolean writable(String text, int longest) {
      return !text.isBlank() && text.length() <= longest && !UNWRITABLE.matcher(text).find()
            && !SecretShapes.shown(text) && !ValueLikeName.reads(text);
   }
}
