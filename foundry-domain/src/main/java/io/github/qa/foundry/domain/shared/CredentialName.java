package io.github.qa.foundry.domain.shared;

import java.util.Arrays;
import java.util.List;
import java.util.Locale;
import java.util.Set;
import java.util.regex.Pattern;
import java.util.stream.IntStream;
import java.util.stream.Stream;

/**
 * Whether a field name names a credential (§11 Données): the name, in any case
 * and without its separators, holds a credential word anywhere
 * ({@code newPassword2}, {@code clientsecret}, {@code x-api-key},
 * {@code password.value}), or one of its words between separators ends with
 * {@code pwd} ({@code userpwd}, {@code loginpwd}, never across words such as
 * {@code setup wdio}), or one of its words, or two words in a row, in camel
 * case or between {@code .}, {@code _} or {@code -}, singular or plural, is a
 * short credential word ({@code userPwd}, {@code card.cvv}) that within a
 * longer word means nothing ({@code shipping}, {@code options}). Shared by the
 * divergences a person reads and the values a team memory learns.
 */
public record CredentialName(String field) {
   private static final List<String> CREDENTIALS = List.of("password", "passwd", "secret", "token", "apikey",
         "authorization", "cookie", "credential", "privatekey", "passphrase", "accesskey");
   private static final Set<String> SHORT_CREDENTIALS = Set.of("pin", "pwd", "otp", "cvv", "cvc", "ssn");
   private static final Pattern SEPARATORS = Pattern.compile("[^A-Za-z0-9]+");
   private static final Pattern WORDS = Pattern.compile("(?<=[a-z0-9])(?=[A-Z])|[^A-Za-z0-9]+");
   private static final String PLURAL = "s";
   private static final String GLUED_PWD = "pwd";

   /** Whether this field name names a credential. */
   public boolean isCredential() {
      String name = SEPARATORS.matcher(field).replaceAll("").toLowerCase(Locale.ROOT);
      return CREDENTIALS.stream().anyMatch(name::contains) || gluedPwd() || shortCredential();
   }

   private boolean gluedPwd() {
      return Arrays.stream(SEPARATORS.split(field)).map(word -> word.toLowerCase(Locale.ROOT))
            .anyMatch(word -> word.endsWith(GLUED_PWD));
   }

   private boolean shortCredential() {
      String[] words = Arrays.stream(WORDS.split(field)).map(word -> word.toLowerCase(Locale.ROOT))
            .toArray(String[]::new);
      return Stream
            .concat(Arrays.stream(words), IntStream.range(1, words.length).mapToObj(end -> words[end - 1] + words[end]))
            .anyMatch(CredentialName::names);
   }

   private static boolean names(String word) {
      return SHORT_CREDENTIALS.contains(word)
            || word.endsWith(PLURAL) && SHORT_CREDENTIALS.contains(word.substring(0, word.length() - 1));
   }
}
