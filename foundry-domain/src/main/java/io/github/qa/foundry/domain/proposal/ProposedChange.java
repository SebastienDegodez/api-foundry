package io.github.qa.foundry.domain.proposal;

/** What an item changes: its provenance and its severity (E1.20). */
record ProposedChange(Provenance provenance, Severity severity) {
   ProposedChange corrected(Correction correction) {
      return new ProposedChange(provenance.corrected(correction), severity);
   }
}
