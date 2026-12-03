package io.github.qa.foundry.domain.contract;

import java.util.Locale;

/**
 * What a finding points to (E1.9): an operation ({@code POST /orders}) or a
 * component of the contract ({@code #/components/schemas/Payment}).
 */
public enum SiteKind {
   OPERATION, COMPONENT;

   /** The kind as written in a report: {@code operation}, {@code component}. */
   public String identifier() {
      return name().toLowerCase(Locale.ROOT);
   }
}
