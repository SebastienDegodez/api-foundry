package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.LinkedHashMap;
import java.util.Locale;
import java.util.Optional;
import java.util.SequencedMap;
import java.util.regex.Pattern;
import java.util.stream.IntStream;

/**
 * An operation of the contract as a template a concrete call matches: same
 * method, as many path segments, each literal segment equal, each parameter
 * segment ({@code {name}}) not empty (E2.3).
 */
public record OperationTemplate(OperationKey operation) {
   private static final Pattern PARAMETER = Pattern.compile("\\{([^}/]+)}");
   private static final String SEPARATOR = "/";

   /** The match of the call, with its path values; none when it does not match. */
   Optional<OperationMatch> match(CallTarget call) {
      String[] template = segments(path());
      String[] concrete = segments(call.path());
      boolean matches = method().equals(call.method().toUpperCase(Locale.ROOT)) && template.length == concrete.length
            && IntStream.range(0, template.length).allMatch(index -> fits(template[index], concrete[index]));
      return Optional.of(matches).filter(Boolean::booleanValue)
            .map(matched -> new OperationMatch(operation, values(template, concrete)));
   }

   /** Whether its path holds no parameter. */
   boolean exact() {
      return !PARAMETER.matcher(path()).find();
   }

   private static PathValues values(String[] template, String[] concrete) {
      SequencedMap<String, String> values = new LinkedHashMap<>();
      IntStream.range(0, template.length).filter(index -> PARAMETER.matcher(template[index]).matches())
            .forEach(index -> values.put(name(template[index]), PercentDecoding.segment(concrete[index])));
      return new PathValues(values);
   }

   private static boolean fits(String template, String concrete) {
      return template.equals(concrete) || PARAMETER.matcher(template).matches() && !concrete.isEmpty();
   }

   private static String name(String segment) {
      return segment.substring(1, segment.length() - 1);
   }

   private static String[] segments(String path) {
      return path.split(SEPARATOR, -1);
   }

   private String method() {
      return operation.value().substring(0, operation.value().indexOf(' '));
   }

   private String path() {
      return operation.value().substring(operation.value().indexOf(' ') + 1);
   }
}
