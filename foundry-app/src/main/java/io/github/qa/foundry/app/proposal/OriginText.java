package io.github.qa.foundry.app.proposal;

import io.github.qa.foundry.app.shared.Messages;
import io.github.qa.foundry.domain.shared.Language;
import java.util.Arrays;
import java.util.Locale;

/**
 * The origin of a value (E1.8) as the review shows it, in the request's
 * language (E1.21): the core writes it {@code contract},
 * {@code dictionary <file>}, {@code memory <file>} (the promoted memory, E4.2),
 * {@code gherkin <scenario>}, {@code technique <algorithm>},
 * {@code arazzo <expression>} (the value an existing Arazzo workflow states for
 * a step, E3.8), {@code dispatch key}, {@code microcks expression} (a field
 * that changes at every observed call, E2.14), {@code ai <provider> <model>}
 * (an AI filled a gap, E4.5), {@code traffic} (copied from an observed call,
 * E2.3), {@code traffic masked} (masked and left to complete, E2.15) or the
 * versioned generator ({@code generators.format v1}); each kind has its message
 * {@code origin.<kind>}, the rest of the text as its parameter.
 */
enum OriginText {
   CONTRACT("contract", "origin.contract"), DISPATCH("dispatch key", "origin.dispatch"), DICTIONARY("dictionary ",
         "origin.dictionary"), MEMORY("memory ", "origin.memory"), GHERKIN("gherkin ",
               "origin.gherkin"), TECHNIQUE("technique ", "origin.technique"), ARAZZO("arazzo ",
                     "origin.arazzo"), REVIEWER("reviewer", "origin.reviewer"), EXPRESSION("microcks expression",
                           "origin.expression"), AI("ai ", "origin.ai"), MASKED("traffic masked",
                                 "origin.masked"), TRAFFIC("traffic", "origin.traffic");

   private final String prefix;
   private final String key;

   OriginText(String prefix, String key) {
      this.prefix = prefix;
      this.key = key;
   }

   /**
    * The kind of an origin, as the review's chips name it: {@code contract},
    * {@code dispatch}, {@code dictionary}, {@code memory}, {@code gherkin},
    * {@code technique}, {@code arazzo}, {@code reviewer} (a person corrected the
    * value, E5.1), {@code expression} (a Microcks expression, E2.14), {@code ai}
    * (E4.5), {@code traffic} and {@code masked} (observed, E2.3, E2.15), else
    * {@code generator}.
    */
   static String kind(String origin) {
      return Arrays.stream(values()).filter(kind -> origin.startsWith(kind.prefix)).findFirst()
            .map(kind -> kind.name().toLowerCase(Locale.ROOT)).orElse("generator");
   }

   /** The origin in that language; a generator's when no other kind writes it. */
   static String of(String origin, Language language) {
      return Arrays.stream(values()).filter(kind -> origin.startsWith(kind.prefix)).findFirst()
            .map(kind -> Messages.text(language, kind.key, origin.substring(kind.prefix.length())))
            .orElseGet(() -> Messages.text(language, "origin.generator", origin));
   }
}
