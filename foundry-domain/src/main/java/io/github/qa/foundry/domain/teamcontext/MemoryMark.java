package io.github.qa.foundry.domain.teamcontext;

/**
 * What a person said of a learned value, and where (E4.2): confirmed by a
 * correction in a proposal, which it names, or discarded for good, in no
 * proposal. A value counts one confirmation per proposal it was corrected in.
 */
public record MemoryMark(MemoryVerdict verdict, String proposal) {
   public MemoryMark {
      proposal = proposal == null ? "" : proposal;
   }
}
