package io.github.qa.foundry.application.teamcontext.api;

/**
 * Published record: the confidence threshold of a team space and whether it
 * allows automatic acceptance above it (E4.3, E1.13), only by the line
 * {@code autoAccept: true} of its {@code config.yaml}: an absent key, any other
 * value and a file that cannot be read allow nothing (deny by default).
 */
public record AutomaticAcceptanceSetting(ConfidenceThresholdSetting threshold, boolean allowed) {
}
