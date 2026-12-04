package io.github.qa.foundry.domain.design;

import java.util.Optional;

/**
 * The first success response an operation declares ({@code 2xx}), none when it
 * declares no success, and what that response holds.
 */
public record OperationAnswer(Optional<SuccessStatus> success, AnswerTerms terms) {
}
