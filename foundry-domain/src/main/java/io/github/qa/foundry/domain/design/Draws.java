package io.github.qa.foundry.domain.design;

import java.util.List;

/**
 * The draws one generated value is made of, in the order a generator asks for
 * them. Where they come from is hidden behind the {@link DrawSource} port: the
 * same {@link DrawKey} gives the same draws (§11 Reproductibilité).
 */
public interface Draws {
   /**
    * A whole number from zero to the bound excluded, every one as likely; the
    * bound is positive.
    */
   int below(int bound);

   /** Sixty-four drawn bits, as a number. */
   long anyLong();

   /** One of the choices, every one as likely; the choices are not empty. */
   default <T> T oneOf(List<T> choices) {
      return choices.get(below(choices.size()));
   }
}
