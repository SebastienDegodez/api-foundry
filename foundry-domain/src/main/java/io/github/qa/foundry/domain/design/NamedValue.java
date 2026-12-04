package io.github.qa.foundry.domain.design;

import java.util.Arrays;
import java.util.List;
import java.util.Locale;
import java.util.Optional;
import java.util.Set;
import java.util.regex.Pattern;
import java.util.stream.IntStream;
import java.util.stream.Stream;

/**
 * A value a divergence may name, as JSON, or none when it is withheld (E2.9,
 * §11 Données): a value is named only when it is a scalar JSON value (never an
 * object nor an array, where anything may travel) of at most {@value #LONGEST}
 * characters, not masked by its sender ({@link MaskedText}), without the shape
 * of a secret, its field and it written as a key and its value on one line
 * ({@link SecretShapes}), on a field whose name, in any case and without its
 * separators, holds no credential word ({@code newPassword2},
 * {@code clientsecret}, {@code x-api-key}) and none of whose words, in camel
 * case or between {@code .}, {@code _} or {@code -}, is a short credential word
 * ({@code userPwd}, {@code card.cvv}). A header value, a query value and a path
 * value are never named.
 */
record NamedValue(Optional<String> json) {
   static final int LONGEST = 64;
   private static final List<String> CREDENTIALS = List.of("password", "passwd", "secret", "token", "apikey",
         "authorization", "cookie", "credential", "privatekey", "passphrase", "accesskey");
   private static final Set<String> SHORT_CREDENTIALS = Set.of("pin", "pwd", "otp", "cvv", "ssn");
   private static final Pattern SEPARATORS = Pattern.compile("[^A-Za-z0-9]+");
   private static final Pattern WORDS = Pattern.compile("(?<=[a-z0-9])(?=[A-Z])|[^A-Za-z0-9]+");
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
    * Whether the field holds a credential word anywhere in its name
    * ({@code password1}), or one of its words, or two words in a row, singular or
    * plural, is a short one ({@code pin}, {@code otp}) that within a longer word
    * means nothing ({@code shipping}, {@code options}).
    */
   static boolean credential(String field) {
      String name = SEPARATORS.matcher(field).replaceAll("").toLowerCase(Locale.ROOT);
      return CREDENTIALS.stream().anyMatch(name::contains) || shortCredential(field);
   }

   private static boolean shortCredential(String field) {
      String[] words = Arrays.stream(WORDS.split(field)).map(word -> word.toLowerCase(Locale.ROOT))
            .toArray(String[]::new);
      return Stream
            .concat(Arrays.stream(words), IntStream.range(1, words.length).mapToObj(end -> words[end - 1] + words[end]))
            .anyMatch(NamedValue::names);
   }

   private static boolean names(String word) {
      return SHORT_CREDENTIALS.contains(word)
            || word.endsWith(PLURAL) && SHORT_CREDENTIALS.contains(word.substring(0, word.length() - 1));
   }
}
