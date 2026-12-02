package io.github.qa.foundry.infrastructure.draws;

import io.github.qa.foundry.domain.design.DrawKey;
import io.github.qa.foundry.domain.design.DrawSource;
import io.github.qa.foundry.domain.design.Draws;
import java.nio.charset.StandardCharsets;

/**
 * The production {@link DrawSource}: SHA-256 in counter mode over the key's
 * text. Block {@code n} of a key is {@code SHA-256(n as 8 bytes, key text in
 * UTF-8)}; the draws read its words in order. The same key always gives the
 * same draws (§11 Reproductibilité), on every platform and Java version, and
 * nothing is drawn from {@code java.util.Random}.
 */
public final class DigestDrawSource implements DrawSource {
   @Override
   public Draws drawsFor(DrawKey key) {
      return new DigestDraws(key.text().getBytes(StandardCharsets.UTF_8));
   }
}
