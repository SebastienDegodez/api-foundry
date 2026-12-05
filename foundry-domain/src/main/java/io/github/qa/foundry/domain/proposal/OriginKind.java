package io.github.qa.foundry.domain.proposal;

import java.math.BigDecimal;
import java.util.Arrays;
import java.util.EnumSet;
import java.util.Locale;
import java.util.Set;
import java.util.regex.Pattern;

/**
 * The kind of a value's origin, read from its text (E1.8), and its fixed weight
 * in the confidence score {@code confidence.origins v1} (E4.6, H2): the ranks
 * of PRD §9 weigh less and less, from the contract to the AI; a value a person
 * wrote, the value a technique sets on the field it varies, the value an
 * existing Arazzo workflow states for a step ({@code arazzo <expression>}: an
 * identifier an earlier step's example answers, a criterion, a value the step
 * writes; E3.8) and a Microcks expression weigh as the contract; a value copied
 * from an observed call is real but nobody checked it, and weighs as the
 * promoted memory; an AI value that applied a versioned skill of the company or
 * the team ({@code ai copilot-cli gpt-4.1 skill payments-iban-rules@a41f9c2},
 * E4.1) weighs a little more than one that applied none or cited a skill
 * without its commit, which nobody can trace to a version. A masked value left
 * to complete, and an origin no kind writes, weigh nothing. Declared from the
 * heaviest to the lightest.
 */
public enum OriginKind {
   REVIEWER("reviewer$", "1.00"), TECHNIQUE("technique \\S", "1.00"), ARAZZO("arazzo \\S", "1.00"), EXPRESSION(
         "microcks expression$", "1.00"), CONTRACT("contract$", "1.00"), GHERKIN("gherkin \\S", "0.90"), DICTIONARY(
               "dictionary \\S", "0.80"), MEMORY("memory \\S", "0.70"), TRAFFIC("traffic$", "0.70"), DISPATCH(
                     "dispatch key$", "0.60"), GENERATOR("[a-z][\\w.-]* v[1-9]\\d*$", "0.60"), AI_SKILL(
                           "ai \\S+ \\S+ skill \\S+@\\S+$", "0.50"), AI("ai \\S+ \\S+(?: skill \\S+)?$",
                                 "0.40"), MASKED("traffic masked$", "0.00"), UNKNOWN("(?!)", "0.00");

   private static final Set<OriginKind> FOR_A_PERSON = EnumSet.of(AI_SKILL, AI, MASKED, UNKNOWN);
   private static final Set<OriginKind> BY_AI = EnumSet.of(AI_SKILL, AI);

   private final Pattern written;
   private final BigDecimal weight;

   OriginKind(String written, String weight) {
      this.written = Pattern.compile(written);
      this.weight = new BigDecimal(weight);
   }

   /**
    * The kind of that origin text ({@code contract}, {@code dictionary
    * pastry-names.csv}, {@code generators.format v1}); {@link #UNKNOWN} for a text
    * no kind writes.
    */
   public static OriginKind of(String origin) {
      return Arrays.stream(values()).filter(kind -> kind.written.matcher(origin).lookingAt()).findFirst()
            .orElse(UNKNOWN);
   }

   /**
    * Whether a value of this origin is for a person to judge, never for an
    * automatic decision (E4.3): an AI's, a masked one's, an unknown one's.
    */
   public boolean needsAPerson() {
      return FOR_A_PERSON.contains(this);
   }

   /**
    * Whether an AI set a value of this origin, with or without a skill (E1.8,
    * E4.4): the share the overview flags (PRD §19, Vue d'ensemble, zone 5).
    */
   public boolean byAi() {
      return BY_AI.contains(this);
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
