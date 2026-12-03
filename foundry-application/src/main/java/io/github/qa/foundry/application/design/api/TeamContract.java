package io.github.qa.foundry.application.design.api;

import io.github.qa.foundry.domain.shared.ApiOwner;

/**
 * Published language: one contract of a team space, as plain text (E1.9): its
 * source ({@value #MICROCKS} or {@value #GIT}), its artifact (the file name
 * Microcks gives it, or its path in the repository), its content and the team
 * spaces its API belongs to (API ownership rule; none: common).
 */
public record TeamContract(String source, String artifact, String content, ApiOwner owner) {
   public static final String MICROCKS = "microcks";
   public static final String GIT = "git";
}
