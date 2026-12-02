package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.Seed;

/**
 * What a sequence of draws depends on: the team's seed (E1.7) and the subject
 * drawn for, the algorithm and the field of one generated value.
 */
public record DrawKey(Seed seed, String subject) {
   /** The seed then the subject, one per line: the text a source draws from. */
   public String text() {
      return seed.value() + "\n" + subject;
   }
}
