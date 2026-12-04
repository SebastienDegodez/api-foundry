package io.github.qa.foundry.domain.design;

/**
 * What a consolidation did not read or did not write, each counted in its
 * report (cost, §11 Données): never silent.
 */
public enum Omission {
   /** A body past the bodies read per place, or past the text of its operation. */
   BODY("body"),
   /** A body that is not valid JSON, or longer than the longest read. */
   UNREADABLE("unreadable"),
   /** A field past the fields of its operation. */
   FIELD("field"),
   /** A call whose status came after the statuses described per operation. */
   STATUS("status"),
   /**
    * A property name that reads as a value (an email, an id, a key), never
    * written.
    */
   NAME("name"),
   /**
    * A query parameter name that reads as a value, or past the names per
    * operation, never written.
    */
   QUERY_NAME("query-name");

   private final String code;

   Omission(String code) {
      this.code = code;
   }

   public String code() {
      return code;
   }
}
