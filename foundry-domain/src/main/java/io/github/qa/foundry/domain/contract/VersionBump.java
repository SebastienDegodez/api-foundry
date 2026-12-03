package io.github.qa.foundry.domain.contract;

/**
 * Which number of a contract's version a change calls to raise (E1.14): the
 * major one for a breaking change, the minor one for a compatible or risky one,
 * the patch for an unchanged shape.
 */
public enum VersionBump {
   MAJOR(0), MINOR(1), PATCH(2);

   private final int position;

   VersionBump(int position) {
      this.position = position;
   }

   /** The position of the number raised, from 0 for the major one. */
   public int position() {
      return position;
   }
}
