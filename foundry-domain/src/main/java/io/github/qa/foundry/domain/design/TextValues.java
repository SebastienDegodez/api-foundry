package io.github.qa.foundry.domain.design;

import java.util.Optional;
import java.util.Random;

/**
 * The text of a string field, first match wins as the v1 table of PRD §9 lists
 * them: its declared pattern, its format, its name.
 */
final class TextValues {
   private final FormattedValues formatted;
   private final NamedValues named;

   TextValues(ValueLanguage language) {
      this.formatted = new FormattedValues(language.names());
      this.named = new NamedValues(language);
   }

   Optional<String> valueOf(ValueField field, Random random) {
      SchemaSpec schema = field.schema();
      return schema.pattern().flatMap(pattern -> PatternValues.matching(pattern, random))
            .or(() -> formatted.valueOf(schema.format(), field.normalizedName(), random))
            .or(() -> named.valueOf(field.normalizedName(), random));
   }
}
