package io.github.qa.foundry.domain.teamcontext;

/**
 * Refusal of a generation whose team configuration has no seed (E1.7): names
 * the file and the missing key; the entry point picks the message.
 */
public final class SeedMissing extends RuntimeException {
   private static final String FILE = ".foundry/config.yaml";
   private static final String KEY = "seed";

   public SeedMissing() {
      super("SeedMissing");
   }

   public String file() {
      return FILE;
   }

   public String key() {
      return KEY;
   }
}
