package io.github.qa.foundry.domain.proposal;

/** A file a proposal delivers: its repository path and its content as text. */
public record ProposedFile(String path, String content) {
}
