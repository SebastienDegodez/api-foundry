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
import java.util.stream.IntStream;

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
   /** How many {@code {parameter}} the expression holds, typed or not. */
   int parameterCount() {
      return (int) PARAMETER.matcher(expression).results().count();
   }

   Optional<SequencedMap<String, String>> match(CharSequence step) {
      List<String> names = new ArrayList<>();
      Matcher matcher = Pattern.compile(regularExpression(names)).matcher(step);
      if (!matcher.matches()) {
         return Optional.empty();
      }
      SequencedMap<String, String> captured = new LinkedHashMap<>();
      IntStream.rangeClosed(1, names.size()).filter(group -> !TYPES.containsKey(names.get(group - 1)))
            .forEach(group -> captured.put(names.get(group - 1), String.valueOf(matcher.group(group))));
      return Optional.of(Collections.unmodifiableSequencedMap(captured));
   }

   /**
    * The expression as an anchored regular expression; the parameter names in
    * order.
    */
   private String regularExpression(List<String> names) {
      StringBuilder regularExpression = new StringBuilder();
      Matcher parameter = PARAMETER.matcher(expression);
      int literal = 0;
      while (parameter.find()) {
         regularExpression.append(Pattern.quote(expression.substring(literal, parameter.start())));
         String name = parameter.group(1).trim();
         names.add(name);
         regularExpression.append(TYPES.getOrDefault(name, ANY));
         literal = parameter.end();
      }
      return regularExpression.append(Pattern.quote(expression.substring(literal))).toString();
   }
}
