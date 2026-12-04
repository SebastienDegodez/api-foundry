package io.github.qa.foundry.domain.design;

/**
 * What a measure did not list, each counted in its report (§11 Données): never
 * silent.
 */
public enum CoverageOmission {
   /** An operation not observed past the operations listed. */
   UNOBSERVED("unobserved"),
   /** A call of an undocumented operation past the operations listed. */
   UNDOCUMENTED_CALL("undocumented-call"),
   /** A use of an undocumented parameter past the parameters listed. */
   PARAMETER("parameter"),
   /**
    * A parameter name that reads as a value, carries a credential or is too long,
    * never listed.
    */
   WITHHELD_PARAMETER("withheld-parameter"),
   /**
    * A call whose pattern reads as a value or is too long, or whose method OpenAPI
    * does not name, never listed.
    */
   WITHHELD_OPERATION("withheld-operation"),
   /** A query name past the names read per call. */
   QUERY_NAME("query-name"),
   /** A call whose reading failed. */
   UNREAD_CALL("unread-call"),
   /**
    * A call no contract documents on purpose: {@code OPTIONS}, or {@code HEAD}
    * where {@code GET} matches the same operation; counted, never listed.
    */
   IMPLICIT_CALL("implicit-call");

   private final String code;

   CoverageOmission(String code) {
      this.code = code;
   }

   public String code() {
      return code;
   }
}
