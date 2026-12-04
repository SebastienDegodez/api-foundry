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
}
