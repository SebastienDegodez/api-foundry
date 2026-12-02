package io.github.qa.foundry.domain.design;

import java.util.Optional;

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

   Optional<String> valueOf(ValueField field, Draws draws) {
      SchemaSpec schema = field.schema();
      return schema.pattern().flatMap(pattern -> PatternValues.matching(pattern, draws))
            .or(() -> formatted.valueOf(schema.format(), field.normalizedName(), draws))
            .or(() -> named.valueOf(field.normalizedName(), draws));
   }
}
