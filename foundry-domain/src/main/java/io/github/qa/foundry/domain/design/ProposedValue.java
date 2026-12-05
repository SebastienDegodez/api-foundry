package io.github.qa.foundry.domain.design;

import java.math.BigDecimal;
import java.util.Set;
import java.util.regex.Pattern;

/**
 * A value the AI proposed for a gap, untrusted (E4.5): it fits its field only
 * when it is a JSON number, string or boolean of at most 512 characters that
 * the field's schema accepts: type, enumeration, range, {@code multipleOf},
 * known format, pattern and length. A number's exponent has at most three
 * digits, checked before any arithmetic: {@code 1E+999999999} would otherwise
 * cost a division of a billion digits, or fail it.
 */
record ProposedValue(String json) {
   private static final int LONGEST = 512;
   private static final Pattern TEXT = Pattern.compile("\"([^\"\\\\\\p{Cntrl}]|\\\\.)*\"");
   private static final Set<String> BOOLEANS = Set.of("true", "false");
   private static final Pattern LONG_EXPONENT = Pattern.compile("[eE][+-]?+0*+\\d{4,}");

   ExampleValue value() {
      return new ExampleValue(json);
   }

   boolean fits(ValueField field) {
      return json.length() <= LONGEST && isScalar() && field.schema().accepts(value()) && isMultiple(field.schema());
   }

   private boolean isScalar() {
      return isBoundedNumber() || TEXT.matcher(json).matches() || BOOLEANS.contains(json);
   }

   private boolean isBoundedNumber() {
      return value().isNumber() && !LONG_EXPONENT.matcher(json).find();
   }

   private boolean isMultiple(SchemaSpec schema) {
      return !value().isNumber() || schema.range().isMultiple(new BigDecimal(json));
   }
}
