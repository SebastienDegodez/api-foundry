package io.github.qa.foundry.cli;

import io.github.qa.foundry.domain.shared.Language;
import java.text.MessageFormat;
import java.util.Locale;
import java.util.ResourceBundle;

/**
 * User-facing text of the CLI, picked from the message file of one language,
 * French or English (E1.21); the core returns a reason and its parameters.
 */
record Messages(Language language) {
   private static final String BUNDLE = "i18n.cli-messages";

   String text(String key, Object... parameters) {
      Locale locale = Locale.forLanguageTag(language.tag());
      ResourceBundle bundle = ResourceBundle.getBundle(BUNDLE, locale,
            ResourceBundle.Control.getNoFallbackControl(ResourceBundle.Control.FORMAT_PROPERTIES));
      return new MessageFormat(bundle.getString(key), locale).format(parameters);
   }
}
