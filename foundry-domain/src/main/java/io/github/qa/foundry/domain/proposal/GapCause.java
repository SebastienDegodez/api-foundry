package io.github.qa.foundry.domain.proposal;

/**
 * Why a gap is left: the technique and algorithm that tried, and the reason
 * code.
 */
public record GapCause(Provenance provenance, String reason) {
}
