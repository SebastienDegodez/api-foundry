package io.github.qa.foundry.domain.proposal;

import java.math.BigDecimal;
import java.util.Arrays;
import java.util.Locale;
import java.util.regex.Pattern;

/**
 * The kind of a value's origin, read from its text (E1.8), and its fixed weight
 * in the confidence score {@code confidence.origins v1} (E4.6, H2): the ranks
 * of PRD §9 weigh less and less, from the contract to the AI; a value a person
 * wrote, the value a technique sets on the field it varies and a Microcks
 * expression weigh as the contract; an AI value that applied a versioned skill
 * of the company or the team ({@code ai copilot-cli gpt-4.1 skill
 * payments-iban-rules@a41f9c2}, E4.1) weighs a little more than one that
 * applied none, still less than a generator. Declared from the heaviest to the
 * lightest; an origin no other kind writes is a generator's.
 */
public enum OriginKind {
   REVIEWER("reviewer$", "1.00"), TECHNIQUE("technique ", "1.00"), EXPRESSION("microcks expression$", "1.00"), CONTRACT(
         "contract$", "1.00"), GHERKIN("gherkin ", "0.90"), DICTIONARY("dictionary ", "0.80"), MEMORY("memory ",
               "0.70"), DISPATCH("dispatch key$", "0.60"), GENERATOR("generators\\.",
                     "0.60"), AI_SKILL("ai \\S+ \\S+ skill \\S+@\\S+$", "0.50"), AI("ai ", "0.40");

   private final Pattern written;
   private final BigDecimal weight;

   OriginKind(String written, String weight) {
      this.written = Pattern.compile(written);
      this.weight = new BigDecimal(weight);
   }

   /**
    * The kind of that origin text ({@code contract}, {@code dictionary
    * pastry-names.csv}, {@code ai copilot-cli gpt-4.1}); {@link #GENERATOR} for a
    * text no kind writes.
    */
   public static OriginKind of(String origin) {
      return Arrays.stream(values()).filter(kind -> kind.written.matcher(origin).lookingAt()).findFirst()
            .orElse(GENERATOR);
   }

   /** Its weight, with two decimals: {@code 0.60}. */
   public BigDecimal weight() {
      return weight;
   }

   /** Its name as the review writes it: {@code generator}, {@code ai-skill}. */
   public String text() {
      return name().toLowerCase(Locale.ROOT).replace('_', '-');
   }
}
