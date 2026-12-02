package io.github.qa.foundry.domain.design;

import java.math.BigDecimal;

/** A declared minimum or maximum, inclusive or exclusive. */
public record NumericBound(BigDecimal value, boolean exclusive) {
}
