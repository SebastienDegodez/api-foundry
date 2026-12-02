package io.github.qa.foundry.infrastructure.draws;

import io.github.qa.foundry.domain.design.Draws;
import java.nio.ByteBuffer;
import java.security.MessageDigest;
import java.security.NoSuchAlgorithmException;

/**
 * The draws of one key: the 32-bit words of its SHA-256 blocks, block after
 * block. A bounded draw rejects the words above the largest multiple of the
 * bound, so that every value below the bound is as likely.
 */
final class DigestDraws implements Draws {
   private static final long WORDS = 1L << 32;

   private final byte[] key;
   private final MessageDigest digest;
   private ByteBuffer block = ByteBuffer.allocate(0);
   private long counter;

   DigestDraws(byte[] key) {
      this.key = key.clone();
      this.digest = sha256();
   }

   @Override
   public int below(int bound) {
      if (bound <= 0) {
         throw new IllegalArgumentException("A bound is positive: " + bound);
      }
      long accepted = WORDS - WORDS % bound;
      long word = nextWord();
      while (word >= accepted) {
         word = nextWord();
      }
      return (int) (word % bound);
   }

   @Override
   public long anyLong() {
      return nextWord() << 32 | nextWord();
   }

   private long nextWord() {
      if (!block.hasRemaining()) {
         digest.update(ByteBuffer.allocate(Long.BYTES).putLong(counter).array());
         block = ByteBuffer.wrap(digest.digest(key));
         counter++;
      }
      return Integer.toUnsignedLong(block.getInt());
   }

   private static MessageDigest sha256() {
      try {
         return MessageDigest.getInstance("SHA-256");
      } catch (NoSuchAlgorithmException impossible) {
         // Every Java platform implements SHA-256.
         throw new IllegalStateException(impossible);
      }
   }
}
