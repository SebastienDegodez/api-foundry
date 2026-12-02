package io.github.qa.foundry.domain.proposal;

import io.github.qa.foundry.domain.shared.AlgorithmRef;
import java.util.Optional;

/**
 * What produced a review item or tried to cover a gap: the technique, as text
 * ({@code nominal}), and the versioned algorithm it ran when it has one
 * (E1.12).
 */
public record Producer(String technique, Optional<AlgorithmRef> algorithm) {
}
