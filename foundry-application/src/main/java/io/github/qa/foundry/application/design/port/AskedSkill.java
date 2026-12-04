package io.github.qa.foundry.application.design.port;

/**
 * A skill or an agent of the company or of the team, as the AI is asked to
 * apply it (E4.1): its name, its description and its instructions. Never a
 * value of a contract, a traffic or a dictionary.
 */
public record AskedSkill(String name, String description, String instructions) {
}
