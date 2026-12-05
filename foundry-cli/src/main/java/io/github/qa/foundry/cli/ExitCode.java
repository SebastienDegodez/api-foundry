package io.github.qa.foundry.cli;

/**
 * The exit codes of the CLI (E1.6, E5.4): they reflect the validity of the
 * artefacts Foundry produced, or a divergence it found, never the conformance
 * of an implementation.
 */
final class ExitCode {
   /** The artefacts are valid: no check of E1.10 failed (flags included). */
   static final int VALID = 0;
   /** The generation could not run: contract, team space, Microcks, file. */
   static final int GENERATION_IMPOSSIBLE = 1;
   /** A check of E1.10 failed on the artefacts. */
   static final int CHECK_FAILED = 2;
   /** An audit found a finding of level error (E1.9): {@code foundry audit}. */
   static final int ERROR_FOUND = 2;
   /**
    * {@code foundry divergences} listed a divergence between a contract and its
    * traffic (E2.9): the pipeline stops on it.
    */
   static final int DIVERGENCE_FOUND = 2;
   /** The command line is not one the CLI understands (sysexits EX_USAGE). */
   static final int USAGE = 64;

   private ExitCode() {
   }
}
