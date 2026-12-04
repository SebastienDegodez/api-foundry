package io.github.qa.foundry.domain.design;

/**
 * Where a divergence is: the part of the call, {@code request} or the status
 * that answered it ({@code 201}), and its field (E2.9).
 */
public record DivergencePlace(String part, DivergenceField field) {
   static final String REQUEST = "request";
   private static final String CALLS = "";
   private static final String BODY = " body";

   /**
    * The calls the field could be judged on, by name: every call for a status or a
    * parameter, those of its status for a header, those that carried the object
    * holding it, in the body of that part, for a body field.
    */
   String scope() {
      return switch (field.location()) {
         case STATUS, QUERY, PATH -> CALLS;
         case HEADER -> part;
         case BODY -> body(part, field.parent());
      };
   }

   static String calls() {
      return CALLS;
   }

   /** The calls whose body of that part carried the object at that path. */
   static String body(String part, FieldPath object) {
      return part + BODY + object.names();
   }
}
