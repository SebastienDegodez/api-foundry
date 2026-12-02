package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.AlgorithmRef;
import io.github.qa.foundry.domain.shared.Seed;
import java.nio.ByteBuffer;
import java.nio.charset.StandardCharsets;
import java.security.MessageDigest;
import java.security.NoSuchAlgorithmException;
import java.util.Random;

/**
 * The random a source draws one field's value from: derived from the team's
 * seed, the source (an algorithm, a dictionary) and the field (operation and
 * path) by SHA-256, so that the same seed gives the same value and fields do
 * not share their draws (§11 Reproductibilité, E1.7).
 */
final class FieldRandom {
   private FieldRandom() {
   }

   static Random of(Seed seed, AlgorithmRef algorithm, ValueField field) {
      return of(seed, algorithm.text(), field);
   }

   static Random of(Seed seed, String source, ValueField field) {
      String input = String.join("\n", seed.value(), source, field.operation().value(), field.path().text());
      try {
         byte[] digest = MessageDigest.getInstance("SHA-256").digest(input.getBytes(StandardCharsets.UTF_8));
         return new Random(ByteBuffer.wrap(digest).getLong());
      } catch (NoSuchAlgorithmException impossible) {
         // Every Java platform implements SHA-256.
         throw new IllegalStateException(impossible);
      }
   }
}
