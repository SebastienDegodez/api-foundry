package io.github.qa.foundry.domain.design;

import java.util.stream.Stream;
import java.util.List;
import java.util.Optional;
import java.util.stream.Stream;

/** Every response an operation declares, in contract order. */
public final class ResponseSpecs {
   private static final String BAD_REQUEST = "400";
   private static final String UNPROCESSABLE = "422";
   private final List<ResponseSpec> responses;

   public ResponseSpecs(List<ResponseSpec> responses) {
      this.responses = List.copyOf(responses);
   }

   /** The responses and the headers each status declares (E2.9). */
   public ResponseSpecs(List<ResponseSpec> responses, DeclaredHeaders headers) {
      this(responses);
   }

   Stream<String> fieldNames() {
      return responses.stream().flatMap(response -> response.content().stream())
            .flatMap(content -> content.body().schema().stream()).flatMap(SchemaSpec::fieldNames);
   }

   /**
    * The first declared success response (2xx), the one a nominal example takes.
    */
   Optional<ResponseSpec> nominal() {
      return responses.stream().filter(ResponseSpec::isSuccess).findFirst();
   }

   /** The declared error responses, in contract order. */
   Stream<ResponseSpec> errors() {
      return responses.stream().filter(ResponseSpec::isError);
   }

   /**
    * The scalar fields of the object body the response of that status declares, in
    * contract order; none when it declares no such body (E2.16).
    */
   List<RequestField> bodyFields(String status) {
      return responses.stream().filter(response -> response.hasStatus(status)).findFirst()
            .flatMap(ResponseSpec::content).flatMap(content -> content.body().schema())
            .map(schema -> schema.bodyFields(FieldPath.root())).orElse(List.of());
   }

   /** Whether one of them describes an event stream. */
   boolean describeStream() {
      return responses.stream().anyMatch(ResponseSpec::describesStream);
   }

   /**
    * The validation error response: the first declared {@code 400}, else the first
    * declared {@code 422}; it receives the negatives (E1.17) and the invalid
    * values of the catalogue techniques (E1.2). None is invented.
    */
   Optional<ResponseSpec> validation() {
      return Stream.of(BAD_REQUEST, UNPROCESSABLE)
            .flatMap(status -> responses.stream().filter(response -> response.hasStatus(status)).limit(1)).findFirst();
   }
}
