package io.github.qa.foundry.domain.design;

/**
 * The AI's answer for one gap (E4.5): the JSON value it proposes, untrusted,
 * and the origin the value takes once its field's schema accepts it
 * ({@code ai <provider> <model>}, with the skill it applied, E4.1).
 */
public record GapAnswer(String json, ValueOrigin origin) {
}
