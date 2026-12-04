package io.github.qa.foundry.domain.teamcontext;

/**
 * One entry of a team space's memory (E4.2): a learned value and its verdict,
 * {@code LearnedValueConfirmed} or {@code LearnedValueDiscarded} as the journal
 * keeps them.
 */
public record MemoryEntry(LearnedValue value, MemoryVerdict verdict) {
   /** A correction to this value: one more confirmation. */
   public static MemoryEntry confirmed(LearnedValue value) {
      return new MemoryEntry(value, MemoryVerdict.CONFIRMED);
   }

   /** This value discarded for good. */
   public static MemoryEntry discarded(LearnedValue value) {
      return new MemoryEntry(value, MemoryVerdict.DISCARDED);
   }

   boolean is(MemoryVerdict expected) {
      return verdict == expected;
   }
}
