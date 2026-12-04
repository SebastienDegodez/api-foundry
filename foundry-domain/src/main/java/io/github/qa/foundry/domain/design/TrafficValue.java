package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.CredentialName;
import java.util.Optional;
import java.util.regex.Pattern;

/**
 * A value observed in a body of the traffic and its field (E4.7):
 * {@code order.status} = {@code SHIPPED}. The field is the dotted path of the
 * member names, letters, digits, {@code _} and {@code -}, at most
 * {@value #LONGEST} characters; the value 1 to {@value #LONGEST} characters,
 * not only spaces, without control or format character ({@code U+FEFF},
 * {@code U+202E}, {@code U+200B}) nor line or paragraph separator. Traffic is
 * untrusted: anything else is no value of the traffic, so it is never proposed
 * nor found.
 */
public record TrafficValue(String field, String value) {
   static final int LONGEST = 128;
   private static final Pattern SHAPE = Pattern.compile("[A-Za-z0-9_-]+(?:\\.[A-Za-z0-9_-]+)*");
   private static final Pattern CONTROL = Pattern.compile("[\\p{Cc}\\p{Cf}\\p{Zl}\\p{Zp}]");

   public TrafficValue {
      if (!fitsField(field) || !fitsValue(value)) {
         throw new IllegalArgumentException("A value of the traffic is a dotted field and a value of bounded length");
      }
   }

   /** The value of this field; none when either is out of shape or bounds. */
   public static Optional<TrafficValue> named(String field, String value) {
      return Optional.ofNullable(field).filter(TrafficValue::fitsField).flatMap(name -> Optional.ofNullable(value)
            .filter(TrafficValue::fitsValue).map(text -> new TrafficValue(name, text)));
   }

   /**
    * Whether it may be proposed to a dictionary (§11 Données): its field names no
    * credential, and its value is neither masked, nor shaped as a secret, nor
    * synthetic, nor shaped as personal data, nor read as a spreadsheet formula.
    */
   boolean isProposable() {
      return !new CredentialName(field).isCredential() && !MaskedText.masks(ExampleValue.ofText(value))
            && !SecretShapes.shown(value) && !SyntheticValues.holds(value) && !PersonalValues.holds(value)
            && !FormulaValues.holds(value);
   }

   /** The last segment of its field, the name a dictionary targets. */
   String name() {
      return field.substring(field.lastIndexOf('.') + 1);
   }

   private static boolean fitsField(String field) {
      return field.length() <= LONGEST && SHAPE.matcher(field).matches();
   }

   private static boolean fitsValue(String value) {
      return !value.isBlank() && value.length() <= LONGEST && !CONTROL.matcher(value).find();
   }
}
