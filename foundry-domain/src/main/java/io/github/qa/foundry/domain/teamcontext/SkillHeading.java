package io.github.qa.foundry.domain.teamcontext;

import java.util.Optional;

/**
 * The front matter of a skill or an agent as its file gives it (E4.1): its
 * {@code name} and its {@code description}, each when it is a text. Untrusted:
 * {@link SkillReading} checks them.
 */
public record SkillHeading(Optional<String> name, Optional<String> description) {
}
