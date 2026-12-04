package io.github.qa.foundry.domain.design;

/**
 * The side of an observed call a field is read from: its request or its
 * response (E2.16).
 */
enum CallSide {
   REQUEST, RESPONSE;

   /** The body of this side. */
   ObservedDocument documentIn(ObservedBodies bodies) {
      return switch (this) {
         case REQUEST -> bodies.request();
         case RESPONSE -> bodies.response();
      };
   }

   /**
    * Where the field sits in an example: {@code request.parameters.name},
    * {@code request.body.quantity}, {@code response.body.size}.
    */
   ValuePath pathOf(RequestField field) {
      return switch (this) {
         case REQUEST -> field.valuePath();
         case RESPONSE -> field.path().inResponseBody();
      };
   }

   /**
    * The exchange with the body field at {@code path} of this side set to
    * {@code value} (E2.14, E2.15).
    */
   ExampleExchange rewritten(ExampleExchange exchange, FieldPath path, ExampleValue value) {
      return switch (this) {
         case REQUEST -> new ExampleExchange(exchange.request().withBodyField(path, value), exchange.response());
         case RESPONSE -> new ExampleExchange(exchange.request(), exchange.response().withBodyField(path, value));
      };
   }
}
