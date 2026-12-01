package io.github.qa.foundry.domain.design;

import java.util.Map;

/**
 * A declared response: status as text, media type, schema and declared examples
 * by name.
 */
public record ResponseSpec(String status, String mediaType, SchemaSpec schema, Map<String, String> declaredExamples) {
}
