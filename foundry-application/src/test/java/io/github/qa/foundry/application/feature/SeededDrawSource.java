package io.github.qa.foundry.application.feature;

import io.github.qa.foundry.domain.design.DrawKey;
import io.github.qa.foundry.domain.design.DrawSource;
import io.github.qa.foundry.domain.design.Draws;

/**
 * A test source of draws: SplitMix64 started from a 64-bit FNV-1a hash of the
 * key's text. Deterministic and well spread, so that the properties of the
 * generators hold over many seeds; the production source lives in the
 * infrastructure.
 */
public final class SeededDrawSource implements DrawSource {
   @Override
   public Draws drawsFor(DrawKey key) {
      return new Sequence(hash(key.text()));
   }

   private static long hash(String text) {
      long hash = 0xcbf29ce484222325L;
      for (char character : text.toCharArray()) {
         hash = (hash ^ character) * 0x100000001b3L;
      }
      return hash;
   }

   private static final class Sequence implements Draws {
      private long state;

      Sequence(long state) {
         this.state = state;
      }

      @Override
      public int below(int bound) {
         return (int) Math.floorMod(anyLong(), (long) bound);
      }

      @Override
      public long anyLong() {
         state += 0x9e3779b97f4a7c15L;
         long mixed = (state ^ (state >>> 30)) * 0xbf58476d1ce4e5b9L;
         mixed = (mixed ^ (mixed >>> 27)) * 0x94d049bb133111ebL;
         return mixed ^ (mixed >>> 31);
      }
   }
}
