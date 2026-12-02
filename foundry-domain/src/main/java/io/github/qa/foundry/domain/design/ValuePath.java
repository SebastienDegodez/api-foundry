package io.github.qa.foundry.domain.design;

import java.util.List;

/**
 * Where a value sits in an example: {@code request.parameters.name},
 * {@code request.body.customer.email}, {@code response.body[0].price}.
 */
public record ValuePath(String text) {
   private static final String PARAMETERS = "request.parameters.";
   private static final String RESPONSE_BODY = "response.body.";

   static ValuePath parameter(String name) {
      return new ValuePath(PARAMETERS + name);
   }

   static ValuePath requestBody() {
      return new ValuePath("request.body");
   }

   static ValuePath responseBody() {
      return new ValuePath("response.body");
   }

   ValuePath property(String name) {
      return new ValuePath(text + "." + name);
   }

   /** Whether it is {@code other} or a path within it. */
   boolean isWithin(ValuePath other) {
      return text.equals(other.text) || text.startsWith(other.text + ".") || text.startsWith(other.text + "[");
   }

   /** Whether it is the place of a request parameter. */
   boolean isParameter() {
      return text.startsWith(PARAMETERS);
   }

   /**
    * The request paths whose value a response field reuses, first found first
    * (E1.8): the request body field at the same path, then, for a property of the
    * response body itself, the request parameter of that name; none outside the
    * response body's properties.
    */
   List<ValuePath> requestCounterparts() {
      if (!text.startsWith(RESPONSE_BODY)) {
         return List.of();
      }
      String member = text.substring(RESPONSE_BODY.length());
      ValuePath body = requestBody().property(member);
      if (member.contains(".") || member.contains("[")) {
         return List.of(body);
      }
      return List.of(body, parameter(member));
   }

   ValuePath element(int index) {
      return new ValuePath(text + "[" + index + "]");
   }
}
