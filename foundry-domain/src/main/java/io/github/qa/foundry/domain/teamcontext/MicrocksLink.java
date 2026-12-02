package io.github.qa.foundry.domain.teamcontext;

import java.net.URI;

/** The Microcks a team space connects at its first launch (E5.6). */
public record MicrocksLink(URI address, ServiceAccount account) {
}
