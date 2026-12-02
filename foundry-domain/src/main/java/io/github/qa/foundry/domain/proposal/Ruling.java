package io.github.qa.foundry.domain.proposal;

/** A verdict with who gave it and when (E1.13). */
public record Ruling(Verdict verdict, DecisionStamp stamp) {
}
