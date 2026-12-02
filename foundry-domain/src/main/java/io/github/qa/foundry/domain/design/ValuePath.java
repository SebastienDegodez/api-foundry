package io.github.qa.foundry.domain.design;

/**
 * Where a value sits in an example: {@code request.parameters.name},
 * {@code request.body.customer.email}, {@code response.body[0].price}.
 */
public record ValuePath(String text) {
   static ValuePath parameter(String name) {
      return new ValuePath("request.parameters." + name);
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

   ValuePath element(int index) {
      return new ValuePath(text + "[" + index + "]");
   }
}
