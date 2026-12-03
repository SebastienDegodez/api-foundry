package io.github.qa.foundry.domain.traffic;

import java.util.Optional;

/**
 * What an observed request names: its path ({@code /pastry/Millefeuille}) and
 * its query, if any ({@code size=S}), OpenTelemetry's {@code url.path} and
 * {@code url.query}.
 */
public record RequestTarget(String path, Optional<String> query) {
}
