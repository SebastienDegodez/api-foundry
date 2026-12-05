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

   /** The text of this key, or the fallback when the message files have none. */
   String textOr(String key, String fallback) {
      return bundle().containsKey(key) ? text(key) : fallback;
   }

   String text(String key, Object... parameters) {
      Locale locale = Locale.forLanguageTag(language.tag());
      return new MessageFormat(bundle().getString(key), locale).format(parameters);
   }

   private ResourceBundle bundle() {
      return ResourceBundle.getBundle(BUNDLE, Locale.forLanguageTag(language.tag()),
            ResourceBundle.Control.getNoFallbackControl(ResourceBundle.Control.FORMAT_PROPERTIES));
   }
}
