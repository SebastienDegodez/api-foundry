package io.github.qa.foundry.domain.design;

import java.util.Optional;

/**
 * One class of observed calls (E2.16): the example its first call gives, and
 * the tally of the calls it stands for and of how their fields varied.
 */
public record ObservedCase(Example first, CaseTally tally) {
   /**
    * Its candidate example: the first call, each response field that changed at
    * every call within one form written as a Microcks expression (E2.14), every
    * value traced: copied from the call ({@code traffic}), masked and left to
    * complete ({@code traffic masked}), or as resolved or rewritten (E2.3, E2.15).
    */
   public Example candidate() {
      return tally.variations().observed(tally.variations().stabilized(first));
   }

   /** How many calls it stands for. */
   public CallCount calls() {
      return tally.calls();
   }

   ObservedCase counted(FieldReadings readings) {
      return new ObservedCase(first, tally.counted(readings));
   }

   public boolean holdsMaskedValue() {
      return tally.variations().holdsMaskedValue();
   }

   /**
    * The same class whose masked body values take the value the resolution gives
    * them, or are noted to complete (E2.15).
    */
   ObservedCase unmasked(Optional<ValueResolution> resolution) {
      return new ObservedCase(tally.variations().unmasked(first, resolution), tally);
   }
}
