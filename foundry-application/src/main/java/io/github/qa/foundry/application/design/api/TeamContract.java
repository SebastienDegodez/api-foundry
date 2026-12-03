package io.github.qa.foundry.application.design.api;

/**
 * Published language: one contract of a team space, as plain text (E1.9): its
 * source ({@value #MICROCKS} or {@value #GIT}), its artifact (the file name
 * Microcks gives it, or its path in the repository) and its content.
 */
public record TeamContract(String source, String artifact, String content) {
   public static final String MICROCKS = "microcks";
   public static final String GIT = "git";
}
