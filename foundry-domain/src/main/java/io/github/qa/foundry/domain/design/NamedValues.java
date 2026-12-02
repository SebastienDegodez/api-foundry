package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Optional;
import java.util.Random;
import java.util.function.Function;

/**
 * The text a string field's name calls for, first match wins: email, IBAN,
 * SIRET, SIREN, phone, first name, last name, postal code, country, currency;
 * in the language and country of the team space.
 */
final class NamedValues {
   private final List<NameRule> rules;

   NamedValues(ValueLanguage language) {
      PersonNames names = language.names();
      this.rules = List.of(new NameRule(List.of("email"), names::email),
            new NameRule(List.of("iban"), CheckDigits::frenchIban), new NameRule(List.of("siret"), CheckDigits::siret),
            new NameRule(List.of("siren"), CheckDigits::siren), new NameRule(List.of("phone"), language::phone),
            new NameRule(List.of("firstname"), names::firstName), new NameRule(List.of("lastname"), names::lastName),
            new NameRule(List.of("zip", "postalcode"), language::postalCode),
            new NameRule(List.of("country"), random -> language.country()),
            new NameRule(List.of("currency"), random -> language.currency()));
   }

   /** The text for a field name in lower case, letters and digits only. */
   Optional<String> valueOf(String normalizedName, Random random) {
      return rules.stream().filter(rule -> rule.matches(normalizedName)).findFirst()
            .map(rule -> rule.value().apply(random));
   }

   /** The words a field name contains to get the rule's value. */
   private record NameRule(List<String> words, Function<Random, String> value) {
      boolean matches(String normalizedName) {
         return words.stream().anyMatch(normalizedName::contains);
      }
   }
}
