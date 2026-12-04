package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.ApiIdentity;

/**
 * Where the name of a path parameter comes from and what tells it: the API of
 * the contract ({@code Order API 1.3}), the dictionary ({@code customers.csv}),
 * the segment before it ({@code carts}), or nothing for a person's own name
 * (E2.8).
 */
public record NamingOrigin(NamingSource source, String detail) {
   static NamingOrigin contract(ApiIdentity api) {
      return new NamingOrigin(NamingSource.CONTRACT, api.displayName());
   }

   static NamingOrigin dictionary(String name) {
      return new NamingOrigin(NamingSource.DICTIONARY, name);
   }

   static NamingOrigin previousSegment(String segment) {
      return new NamingOrigin(NamingSource.PREVIOUS_SEGMENT, segment);
   }

   /** A name a person wrote in a correction (E2.12). */
   public static NamingOrigin person() {
      return new NamingOrigin(NamingSource.PERSON, "");
   }
}
