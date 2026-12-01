package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Map;

/** What the designer reads to resolve a value; no parser type. */
public record SchemaSpec(String type, String format, List<String> enumeration, String example,
      Map<String, SchemaSpec> properties, List<String> requiredProperties, SchemaSpec items) {
}
