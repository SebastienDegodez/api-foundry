package io.github.qa.foundry.domain.design;

/** A value observed in traffic and the number of exchanges it was seen in. */
public record ObservedValueCount(TrafficValue value, int observations) {
}
