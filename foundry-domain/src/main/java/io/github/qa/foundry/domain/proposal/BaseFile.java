package io.github.qa.foundry.domain.proposal;

/**
 * A file a change rewrites, as the base branch must hold it (E5.3): its
 * repository path and the identity of the content the change was computed from.
 * A base holding another content, or none, would see lines merged since
 * silently reverted.
 */
public record BaseFile(String path, BlobId blob) {
}
