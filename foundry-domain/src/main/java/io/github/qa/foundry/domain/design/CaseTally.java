package io.github.qa.foundry.domain.design;

/**
 * The calls of one class (E2.16) and how each field its contract declares
 * varied across them (E2.14, E2.15).
 */
record CaseTally(CallCount calls, FieldVariations variations) {
   /** The tally of a class after its first call. */
   static CaseTally first(FieldReadings readings) {
      return new CaseTally(CallCount.one(), FieldVariations.of(readings));
   }

   /** The tally once one more call of the class gave these values. */
   CaseTally counted(FieldReadings readings) {
      return new CaseTally(calls.plusOne(), variations.next(readings));
   }
}
