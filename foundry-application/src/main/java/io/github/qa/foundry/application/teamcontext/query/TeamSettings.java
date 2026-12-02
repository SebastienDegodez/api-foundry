package io.github.qa.foundry.application.teamcontext.query;

import java.util.Optional;

/**
 * Read model: the team space, its seed when it has one, its PR language and its
 * examples mode.
 */
public record TeamSettings(String teamSpace, Optional<String> seed, String prLanguage, String examples) {
}
