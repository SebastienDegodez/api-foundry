package io.github.qa.foundry.domain.design;

/**
 * The type a schema declares, as OpenAPI writes it ({@code object},
 * {@code string}…; none for an untyped schema), and whether it admits
 * {@code null} besides: {@code nullable: true} in OpenAPI 3.0,
 * {@code type: [string, "null"]} in 3.1 (E2.16).
 */
public record DeclaredType(String name, boolean nullable) {
   /** A type that admits no {@code null}. */
   public static DeclaredType of(String name) {
      return new DeclaredType(name, false);
   }
}
