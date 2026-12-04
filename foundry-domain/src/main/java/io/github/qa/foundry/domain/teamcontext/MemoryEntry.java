package io.github.qa.foundry.domain.teamcontext;

/**
 * One entry of a team space's memory (E4.2): a learned value and its mark,
 * {@code LearnedValueConfirmed} in a proposal or {@code LearnedValueDiscarded}
 * as the journal keeps them.
 */
public record MemoryEntry(LearnedValue value, MemoryMark mark) {
   /**
    * A correction to this value in this proposal: one more confirmation, unless
    * the proposal already confirmed it.
    */
   public static MemoryEntry confirmed(LearnedValue value, String proposal) {
      return new MemoryEntry(value, new MemoryMark(MemoryVerdict.CONFIRMED, proposal));
   }

   /** This value discarded for good. */
   public static MemoryEntry discarded(LearnedValue value) {
      return new MemoryEntry(value, new MemoryMark(MemoryVerdict.DISCARDED, ""));
   }

   /** Confirmed or discarded. */
   public MemoryVerdict verdict() {
      return mark.verdict();
   }

   /** The proposal a confirmation was made in; empty for a discard. */
   public String proposal() {
      return mark.proposal();
   }

   boolean is(MemoryVerdict expected) {
      return mark.verdict() == expected;
   }
}
