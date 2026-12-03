package io.github.qa.foundry.domain.contract;

import java.util.Locale;

/**
 * The compatibility of a proposed contract with the contract it replaces, by
 * {@code diff.classifier v1} (E1.14): the verdict of its worst change, or
 * unchanged when its shape is the same; and the version number it calls to
 * raise.
 */
public enum Compatibility {
   UNCHANGED(VersionBump.PATCH), COMPATIBLE(VersionBump.MINOR), RISKY(VersionBump.MINOR), BREAKING(VersionBump.MAJOR);

   private final VersionBump bump;

   Compatibility(VersionBump bump) {
      this.bump = bump;
   }

   public static Compatibility of(ChangeVerdict worst) {
      return valueOf(worst.name());
   }

   public VersionBump bump() {
      return bump;
   }

   /** The compatibility as written: {@code breaking}. */
   public String identifier() {
      return name().toLowerCase(Locale.ROOT);
   }
}
