package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.Optional;
import java.util.Set;
import java.util.regex.Pattern;
import java.util.stream.Collectors;
import java.util.stream.Stream;

/**
 * One operation of a REST contract: its key and what it exchanges, its request
 * and every response it declares.
 */
public record ContractOperation(OperationKey operation, OperationSpec spec) {
   private static final Pattern PATH_PARAMETER = Pattern.compile("\\{([^}]+)}");

   /**
    * The {@code nominal} example of the operation: its request's nominal values
    * and its first declared success response; none without a success response.
    */
   public Optional<Example> nominalExample() {
      ExampleKey key = new ExampleKey(operation, Technique.NOMINAL.text());
      return spec.nominalExchange().map(exchange -> new Example(key, Technique.NOMINAL, exchange));
   }

   /**
    * The examples of its declared error responses and their negatives; none when
    * it declares no error response (E1.2, E1.17).
    */
   public Stream<Example> errorExamples() {
      return spec.errorExamples(operation, pathParameters());
   }

   /**
    * What the design reports about it, in this order: no declared error response
    * (E1.2), a stream it offers but does not describe (E1.4).
    */
   Stream<DesignNotice> notices() {
      return Stream
            .of(Optional.of(DesignNoticeReason.NO_DECLARED_ERROR_RESPONSE).filter(reason -> !spec.declaresError()),
                  Optional.of(DesignNoticeReason.STREAMING_NOT_DESCRIBED).filter(reason -> spec.streamNotDescribed()))
            .flatMap(Optional::stream).map(reason -> new DesignNotice(operation, reason));
   }

   /**
    * Whether an example a technique designed for it may be kept: not when its
    * request asks for a stream the operation does not describe (E1.4).
    */
   boolean admits(Example example) {
      return !(spec.streamNotDescribed() && example.request().asksForStream());
   }

   /**
    * The parameters its path template names: {@code name} in
    * {@code /pastry/{name}}.
    */
   private Set<String> pathParameters() {
      return PATH_PARAMETER.matcher(operation.value()).results().map(match -> match.group(1))
            .collect(Collectors.toUnmodifiableSet());
   }
}
