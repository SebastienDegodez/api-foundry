package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Locale;
import java.util.Optional;

/**
 * A value a divergence may name, as JSON, or none when it is withheld (E2.9,
 * §11 Données): a value is named only when it is a JSON value of at most
 * {@value #LONGEST} characters, not masked by its sender ({@link MaskedText}),
 * without the shape of a secret, its field and it written as a key and its
 * value on one line ({@link SecretShapes}), on a field not named like a
 * credential. A header value, a query value and a path value are never named.
 */
record NamedValue(Optional<String> json) {
   static final int LONGEST = 64;
   private static final List<String> CREDENTIALS = List.of("password", "passwd", "secret", "token", "apikey",
         "authorization", "cookie", "credential", "privatekey");

   static NamedValue withheld() {
      return new NamedValue(Optional.empty());
   }

   /** The value of a body field, named when it may be. */
   static NamedValue of(String field, ExampleValue value) {
      return new NamedValue(Optional.of(value).filter(json -> json.json().length() <= LONGEST)
            .filter(json -> !MaskedText.masks(json)).filter(json -> !credential(field))
            .filter(json -> !SecretShapes.shown(field + ": " + json.text())).map(ExampleValue::json));
   }

   private static boolean credential(String field) {
      String name = field.toLowerCase(Locale.ROOT).replace("_", "").replace("-", "");
      return CREDENTIALS.stream().anyMatch(name::contains);
   }
}
