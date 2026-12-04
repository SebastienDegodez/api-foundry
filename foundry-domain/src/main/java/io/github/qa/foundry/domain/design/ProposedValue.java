package io.github.qa.foundry.domain.design;

import java.math.BigDecimal;
import java.util.Set;
import java.util.regex.Pattern;

/**
 * A value the AI proposed for a gap, untrusted (E4.5): it fits its field only
 * when it is a JSON number, string or boolean of at most 512 characters that
 * the field's schema accepts: type, enumeration, range, {@code multipleOf},
 * known format, pattern and length.
 */
record ProposedValue(String json) {
   private static final int LONGEST = 512;
   private static final Pattern TEXT = Pattern.compile("\"([^\"\\\\\\p{Cntrl}]|\\\\.)*\"");
   private static final Set<String> BOOLEANS = Set.of("true", "false");

   ExampleValue value() {
      return new ExampleValue(json);
   }

   boolean fits(ValueField field) {
      return json.length() <= LONGEST && isScalar() && field.schema().accepts(value()) && isMultiple(field.schema());
   }

   private boolean isScalar() {
      return value().isNumber() || TEXT.matcher(json).matches() || BOOLEANS.contains(json);
   }

   private boolean isMultiple(SchemaSpec schema) {
      return !value().isNumber() || schema.range().isMultiple(new BigDecimal(json));
   }
}
