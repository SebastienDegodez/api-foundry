package io.github.qa.foundry.domain.design;

import java.util.ArrayList;
import java.util.Collections;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.SequencedMap;
import java.util.regex.Matcher;
import java.util.regex.Pattern;

/**
 * A reusable step pattern in the Cucumber Expressions style:
 * {@code Claire commande un {name} taille {size}} (E1.3). Each
 * {@code {parameter}} captures the text of the field of that name; the
 * anonymous {@code {}} and the types {@code {int}}, {@code {float}},
 * {@code {word}} and {@code {string}} capture without naming a field. The whole
 * step must match.
 */
public record StepPattern(String expression) {
   private static final Pattern PARAMETER = Pattern.compile("\\{([^{}]*)}");
   private static final Map<String, String> TYPES = Map.of("", "(.*)", "int", "(-?\\d+)", "float", "(-?\\d*\\.?\\d+)",
         "word", "(\\S+)", "string", "\"([^\"]*)\"");
   private static final String ANY = "(.+?)";

   public StepPattern {
      if (expression == null || expression.isBlank()) {
         throw new IllegalArgumentException("A step pattern has an expression");
      }
   }

   /** The values a step captures by field name, if the whole step matches. */
   Optional<SequencedMap<String, String>> match(String step) {
      List<String> names = new ArrayList<>();
      Matcher matcher = Pattern.compile(regex(names)).matcher(step);
      if (!matcher.matches()) {
         return Optional.empty();
      }
      SequencedMap<String, String> captured = new LinkedHashMap<>();
      for (int group = 1; group <= names.size(); group++) {
         String name = names.get(group - 1);
         if (!TYPES.containsKey(name)) {
            captured.put(name, matcher.group(group));
         }
      }
      return Optional.of(Collections.unmodifiableSequencedMap(captured));
   }

   /**
    * The expression as an anchored regular expression; the parameter names in
    * order.
    */
   private String regex(List<String> names) {
      StringBuilder regex = new StringBuilder();
      Matcher parameter = PARAMETER.matcher(expression);
      int literal = 0;
      while (parameter.find()) {
         regex.append(Pattern.quote(expression.substring(literal, parameter.start())));
         String name = parameter.group(1).trim();
         names.add(name);
         regex.append(TYPES.getOrDefault(name, ANY));
         literal = parameter.end();
      }
      return regex.append(Pattern.quote(expression.substring(literal))).toString();
   }
}
