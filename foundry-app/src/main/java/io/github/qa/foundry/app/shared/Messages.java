package io.github.qa.foundry.app.shared;

import io.github.qa.foundry.domain.shared.Language;
import jakarta.ws.rs.core.HttpHeaders;
import java.text.MessageFormat;
import java.util.Locale;
import java.util.Map;
import java.util.ResourceBundle;
import java.util.function.Function;
import java.util.stream.Collectors;

/**
 * User-facing text, picked from the message file of one language, French or
 * English (E1.21, §11 Langues); the core returns a reason and its parameters.
 */
public final class Messages {
   private static final String BUNDLE = "i18n.messages";
   private static final String UI_PREFIX = "ui.";

   private Messages() {
   }

   /**
    * The language the person chose: the first supported one their request accepts,
    * English otherwise.
    */
   public static Language of(HttpHeaders headers) {
      return Language.preferredAmong(headers.getAcceptableLanguages().stream().map(Locale::toLanguageTag).toList());
   }

   public static Refusal refusal(HttpHeaders headers, String reason, Object... parameters) {
      return new Refusal(reason, text(of(headers), reason, parameters));
   }

   public static String text(Language language, String key, Object... parameters) {
      return new MessageFormat(bundle(language).getString(key), locale(language)).format(parameters);
   }

   /** The web page's labels: every {@code ui.*} key, as written. */
   public static Map<String, String> ui(Language language) {
      ResourceBundle bundle = bundle(language);
      return bundle.keySet().stream().filter(key -> key.startsWith(UI_PREFIX))
            .collect(Collectors.toMap(Function.identity(), bundle::getString));
   }

   private static ResourceBundle bundle(Language language) {
      return ResourceBundle.getBundle(BUNDLE, locale(language),
            ResourceBundle.Control.getNoFallbackControl(ResourceBundle.Control.FORMAT_PROPERTIES));
   }

   private static Locale locale(Language language) {
      return Locale.forLanguageTag(language.tag());
   }
}
