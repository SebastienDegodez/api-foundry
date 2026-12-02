package io.github.qa.foundry.app.shared;

import jakarta.ws.rs.core.HttpHeaders;
import java.text.MessageFormat;
import java.util.Locale;
import java.util.ResourceBundle;

/**
 * User-facing text, picked from the message file of the request's language,
 * French or English (E1.21); the core returns a reason and its parameters.
 */
public final class Messages {
   private static final String BUNDLE = "i18n.messages";

   private Messages() {
   }

   public static Refusal refusal(HttpHeaders headers, String reason, Object... parameters) {
      return new Refusal(reason, text(headers, reason, parameters));
   }

   /** The message of a reason in the request's language. */
   public static String text(HttpHeaders headers, String reason, Object... parameters) {
      Locale locale = headers.getAcceptableLanguages().stream().findFirst().orElse(Locale.ENGLISH);
      return text(locale, reason, parameters);
   }

   /** The message of a reason in that language, with its parameters. */
   public static String text(Locale locale, String reason, Object... parameters) {
      ResourceBundle bundle = ResourceBundle.getBundle(BUNDLE, locale,
            ResourceBundle.Control.getNoFallbackControl(ResourceBundle.Control.FORMAT_PROPERTIES));
      return new MessageFormat(bundle.getString(reason), locale).format(parameters);
   }
}
