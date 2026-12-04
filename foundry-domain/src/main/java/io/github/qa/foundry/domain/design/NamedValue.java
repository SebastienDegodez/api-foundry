package io.github.qa.foundry.domain.design;

import java.util.Arrays;
import java.util.Locale;
import java.util.Optional;
import java.util.Set;
import java.util.regex.Pattern;
import java.util.stream.IntStream;

/**
 * A value a divergence may name, as JSON, or none when it is withheld (E2.9,
 * §11 Données): a value is named only when it is a scalar JSON value (never an
 * object nor an array, where anything may travel) of at most {@value #LONGEST}
 * characters, not masked by its sender ({@link MaskedText}), without the shape
 * of a secret, its field and it written as a key and its value on one line
 * ({@link SecretShapes}), on a field none of whose words, in camel case or
 * between {@code .}, {@code _} or {@code -}, names a credential
 * ({@code userPwd}, {@code access_token}, {@code x-api-key}). A header value, a
 * query value and a path value are never named.
 */
record NamedValue(Optional<String> json) {
   static final int LONGEST = 64;
   private static final Set<String> CREDENTIALS = Set.of("password", "passwd", "pwd", "secret", "token", "apikey",
         "authorization", "cookie", "credential", "privatekey", "pin", "passphrase", "otp", "cvv", "ssn", "accesskey");
   private static final Pattern WORDS = Pattern.compile("(?<=[a-z0-9])(?=[A-Z])|[^A-Za-z0-9]+");
   private static final int WORDS_JOINED = 2;
   private static final String PLURAL = "s";

   static NamedValue withheld() {
      return new NamedValue(Optional.empty());
   }

   /** The value of a body field, named when it may be. */
   static NamedValue of(String field, ExampleValue value) {
      return new NamedValue(Optional.of(value).filter(json -> json.json().length() <= LONGEST)
            .filter(json -> !json.json().startsWith("{") && !json.json().startsWith("["))
            .filter(json -> !MaskedText.masks(json)).filter(json -> !credential(field))
            .filter(json -> !SecretShapes.shown(field + ": " + json.text())).map(ExampleValue::json));
   }

   /**
    * Whether a word of the field, or two words in a row ({@code api},
    * {@code key}), singular or plural, names a credential.
    */
   static boolean credential(String field) {
      String[] words = Arrays.stream(WORDS.split(field)).map(word -> word.toLowerCase(Locale.ROOT))
            .filter(word -> !word.isEmpty()).toArray(String[]::new);
      return IntStream.range(0, words.length)
            .anyMatch(start -> IntStream.rangeClosed(1, WORDS_JOINED).filter(count -> start + count <= words.length)
                  .mapToObj(count -> String.join("", Arrays.copyOfRange(words, start, start + count)))
                  .anyMatch(NamedValue::names));
   }

   private static boolean names(String word) {
      return CREDENTIALS.contains(word)
            || word.endsWith(PLURAL) && CREDENTIALS.contains(word.substring(0, word.length() - 1));
   }
}
