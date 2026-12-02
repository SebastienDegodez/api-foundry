package io.github.qa.foundry.application.teamcontext.api;

/**
 * Published record: a file of the team folder as it is and as an edit revises
 * it (E5.3); its repository path ({@code .foundry/config.yaml}) and both texts.
 */
public record TeamFolderRevision(String path, String current, String revised) {
}
