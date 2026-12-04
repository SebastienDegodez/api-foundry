package io.github.qa.foundry.application.design.port;

/**
 * One gap as the AI is asked about it: its operation ({@code POST /pastry}),
 * its path ({@code request.body.price}), its field name and its schema as JSON
 * text (type, format, pattern, bounds, lengths, {@code multipleOf}).
 */
public record AskedField(String operation, String path, String name, String schema) {
}
