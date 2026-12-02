package io.github.qa.foundry.infrastructure.checks;

import com.networknt.schema.Error;
import java.util.Collection;
import java.util.Comparator;
import java.util.HashSet;
import java.util.List;
import java.util.Map;
import java.util.Set;
import java.util.stream.Collectors;
import java.util.stream.Stream;

/**
 * The errors of a file against a JSON schema, read as a person would: a
 * {@code oneOf} that no alternative matches is explained by the alternative
 * that comes closest (the fewest errors), not by every alternative. An example
 * with an unknown property thus reports that property, not the properties of a
 * request/response pair that a unidirectional message would not know.
 */
record SchemaErrors(List<Error> errors) {
   private static final String ONE_OF = "oneOf";

   SchemaErrors {
      errors = List.copyOf(errors);
   }

   /** The errors kept: every {@code oneOf} replaced by its closest alternative. */
   List<Error> explained() {
      Set<Error> dropped = new HashSet<>();
      errors.stream().filter(error -> ONE_OF.equals(error.getKeyword()))
            .forEach(oneOf -> dropped.addAll(farAlternatives(oneOf)));
      return errors.stream().filter(error -> !dropped.contains(error)).toList();
   }

   private List<Error> farAlternatives(Error oneOf) {
      String evaluation = oneOf.getEvaluationPath() + "/";
      Map<String, List<Error>> byAlternative = errors.stream()
            .filter(error -> error.getEvaluationPath().toString().startsWith(evaluation)
                  && within(error, oneOf.getInstanceLocation().toString()))
            .collect(Collectors.groupingBy(error -> alternative(error, evaluation)));
      if (byAlternative.isEmpty()) {
         return List.of();
      }
      List<Error> closest = byAlternative.values().stream().min(Comparator.comparingInt(List::size)).orElseThrow();
      return Stream
            .concat(Stream.of(oneOf),
                  byAlternative.values().stream().filter(group -> group != closest).flatMap(Collection::stream))
            .toList();
   }

   private static boolean within(Error error, String instance) {
      String location = error.getInstanceLocation().toString();
      return location.equals(instance) || location.startsWith(instance + "/");
   }

   private static String alternative(Error error, String evaluation) {
      String rest = error.getEvaluationPath().toString().substring(evaluation.length());
      int end = rest.indexOf('/');
      return end < 0 ? rest : rest.substring(0, end);
   }
}
