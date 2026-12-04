package io.github.qa.foundry.domain.design;

import java.util.regex.Pattern;

/**
 * Whether a name an observed call gives, a query parameter, a response header
 * or a body member, may be listed (§11 Données): plain (letters, digits,
 * {@code _}, {@code -}, {@code .}, {@code $}), at most {@value #LONGEST}
 * characters, without the shape of a secret, not reading as a value
 * ({@link ValueLikeName}: an email, a UUID, a number, a key or a token). Any
 * other is counted, never listed.
 */
final class ObservedName {
   static final int LONGEST = 64;
   private static final Pattern PLAIN = Pattern.compile("[A-Za-z0-9_.$-]{1," + LONGEST + "}");

   private ObservedName() {
   }

   static boolean listable(String name) {
      return PLAIN.matcher(name).matches() && !SecretShapes.shown(name) && !ValueLikeName.reads(name);
   }
}
