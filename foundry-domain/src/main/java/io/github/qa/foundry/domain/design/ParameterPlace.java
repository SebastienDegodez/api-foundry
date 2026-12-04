package io.github.qa.foundry.domain.design;

/** Where a parameter goes, as OpenAPI and Arazzo write it ({@code in}). */
public enum ParameterPlace {
   PATH("path"), QUERY("query"), HEADER("header"), COOKIE("cookie");

   private final String code;

   ParameterPlace(String code) {
      this.code = code;
   }

   /** As OpenAPI and Arazzo write it: {@code path}. */
   public String code() {
      return code;
   }
}
