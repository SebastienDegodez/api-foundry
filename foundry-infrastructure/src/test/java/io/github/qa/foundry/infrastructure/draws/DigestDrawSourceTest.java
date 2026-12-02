package io.github.qa.foundry.infrastructure.draws;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertNotEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.domain.design.DrawKey;
import io.github.qa.foundry.domain.design.Draws;
import io.github.qa.foundry.domain.shared.Seed;
import java.nio.ByteBuffer;
import java.nio.charset.StandardCharsets;
import java.security.MessageDigest;
import java.util.HashSet;
import java.util.List;
import java.util.Set;
import java.util.stream.IntStream;
import java.util.stream.LongStream;
import org.junit.jupiter.api.Test;

/**
 * The production source of draws (§11 Reproductibilité): SHA-256 in counter
 * mode, checked against the definition written apart from the adapter.
 */
class DigestDrawSourceTest {
   private static final DrawKey KEY = new DrawKey(new Seed("4211"), "generators.format v1\nPOST /orders\niban");
   private static final DigestDrawSource SOURCE = new DigestDrawSource();

   @Test
   void theDrawsAreTheWordsOfTheKeysSha256BlocksInCounterMode() throws Exception {
      Draws draws = SOURCE.drawsFor(KEY);
      List<Long> words = words(KEY, 3);

      // Twelve longs read the twenty-four words of three blocks, across their edges.
      for (int index = 0; index < 12; index++) {
         assertEquals(words.get(2 * index) << 32 | words.get(2 * index + 1), draws.anyLong(), "long " + index);
      }
   }

   @Test
   void aBoundedDrawIsTheFirstWordBelowTheLargestMultipleOfTheBound() throws Exception {
      // About 30 % of the words are above 2 × 1 500 000 000 and must be rejected.
      int bound = 1_500_000_000;
      long accepted = 2L * bound;
      for (int seed = 0; seed < 50; seed++) {
         DrawKey key = new DrawKey(new Seed(Integer.toString(seed)), "subject");
         long expected = words(key, 3).stream().filter(word -> word < accepted).findFirst().orElseThrow() % bound;

         assertEquals(expected, SOURCE.drawsFor(key).below(bound), "seed " + seed);
      }
   }

   @Test
   void aSmallBoundTakesTheWordModuloTheBound() throws Exception {
      Draws draws = SOURCE.drawsFor(KEY);
      List<Long> words = words(KEY, 1);

      for (int index = 0; index < 8; index++) {
         assertEquals(words.get(index) % 10, draws.below(10), "draw " + index);
      }
   }

   @Test
   void theSameKeyGivesTheSameDrawsAndAnotherKeyOthers() {
      DrawKey otherSeed = new DrawKey(new Seed("4212"), KEY.subject());
      DrawKey otherSubject = new DrawKey(KEY.seed(), "generators.format v1\nPOST /refunds\niban");

      assertEquals(longs(KEY), longs(KEY));
      assertNotEquals(longs(KEY), longs(otherSeed));
      assertNotEquals(longs(KEY), longs(otherSubject));
   }

   @Test
   void everyValueBelowTheBoundIsDrawn() {
      Draws draws = SOURCE.drawsFor(KEY);
      Set<Integer> drawn = new HashSet<>();

      IntStream.range(0, 1000).forEach(index -> drawn.add(draws.below(7)));

      assertEquals(Set.of(0, 1, 2, 3, 4, 5, 6), drawn);
      assertEquals(0, SOURCE.drawsFor(KEY).below(1));
   }

   @Test
   void oneOfPicksEveryChoice() {
      Draws draws = SOURCE.drawsFor(KEY);
      Set<String> picked = new HashSet<>();

      IntStream.range(0, 100).forEach(index -> picked.add(draws.oneOf(List.of("a", "b", "c"))));

      assertEquals(Set.of("a", "b", "c"), picked);
   }

   @Test
   void aBoundIsPositive() {
      Draws draws = SOURCE.drawsFor(KEY);

      assertThrows(IllegalArgumentException.class, () -> draws.below(0));
      assertThrows(IllegalArgumentException.class, () -> draws.below(-3));
      assertTrue(draws.below(Integer.MAX_VALUE) >= 0);
   }

   @Test
   void theKeyIsCopied() throws Exception {
      byte[] key = KEY.text().getBytes(StandardCharsets.UTF_8);
      Draws draws = new DigestDraws(key);
      key[0] = 'x';

      assertEquals(words(KEY, 1).get(0) << 32 | words(KEY, 1).get(1), draws.anyLong());
   }

   private static List<Long> longs(DrawKey key) {
      Draws draws = SOURCE.drawsFor(key);
      return LongStream.range(0, 4).map(index -> draws.anyLong()).boxed().toList();
   }

   /**
    * The unsigned 32-bit words of SHA-256(counter as 8 bytes, key text), block
    * after block.
    */
   private static List<Long> words(DrawKey key, int blocks) throws Exception {
      ByteBuffer all = ByteBuffer.allocate(32 * blocks);
      for (long counter = 0; counter < blocks; counter++) {
         MessageDigest digest = MessageDigest.getInstance("SHA-256");
         digest.update(ByteBuffer.allocate(8).putLong(counter).array());
         all.put(digest.digest(key.text().getBytes(StandardCharsets.UTF_8)));
      }
      all.flip();
      return IntStream.range(0, 8 * blocks).mapToObj(index -> Integer.toUnsignedLong(all.getInt())).toList();
   }
}
