package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Optional;
import java.util.stream.Stream;

/** Every response an operation declares, in contract order. */
public final class ResponseSpecs {
   private static final String BAD_REQUEST = "400";
   private static final String UNPROCESSABLE = "422";
   private static final String DEFAULT = "default";
   private static final String RANGE = "XX";
   private final List<ResponseSpec> responses;
   private final DeclaredHeaders headers;

   /** Responses that declare no header. */
   public ResponseSpecs(List<ResponseSpec> responses) {
      this(responses, DeclaredHeaders.none());
   }

   /** The responses and the headers each status declares (E2.9). */
   public ResponseSpecs(List<ResponseSpec> responses, DeclaredHeaders headers) {
      this.responses = List.copyOf(responses);
      this.headers = headers;
   }

   /**
    * The declared response a call answered with that status takes: the one of its
    * code, else of its range ({@code 4XX}), else {@code default}; none when the
    * operation declares none of them (E2.9).
    */
   Optional<ResponseSpec> answering(String status) {
      return Stream.of(status, status.substring(0, Math.min(1, status.length())) + RANGE, DEFAULT).flatMap(
            declared -> responses.stream().filter(response -> response.status().equalsIgnoreCase(declared)).limit(1))
            .findFirst();
   }

   /** Whether the response the call takes declares that header. */
   boolean declaresHeader(ResponseSpec response, String name) {
      return headers.declares(response.status(), name);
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

   /** The scalar fields the response body of that status always carries. */
   List<RequestField> requiredBodyFields(String status) {
      return responses.stream().filter(response -> response.hasStatus(status)).findFirst()
            .flatMap(ResponseSpec::content).flatMap(content -> content.body().schema())
            .map(schema -> schema.requiredBodyFields(FieldPath.root())).orElse(List.of());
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
