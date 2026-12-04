package io.github.qa.foundry.domain.design;

/**
 * A top-level field of the success body and the enumerated value it must hold.
 */
public record FieldCriterion(String field, String value) {
   /** {@code $response.body#/status == 'PAID'}. */
   public String condition() {
      return "$response.body#/" + field + " == '" + value + "'";
   }

   String pointer() {
      return "/" + field;
   }

   /** Whether the text answers the value: equal, or the same number. */
   boolean answeredBy(String answered) {
      return ScalarText.same(value, answered);
   }
}
