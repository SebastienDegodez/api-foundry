package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.Optional;

/**
 * What a value source is asked about: the field's operation, its path in the
 * example, its name, its schema, and the value an enclosing declared example
 * gives it (the operation's example, or a member or element of the enclosing
 * object's or array's example). Evolution rule: additions only.
 */
public record ValueField(OperationKey operation, ValuePath path, String name, SchemaSpec schema,
      Optional<ExampleValue> enclosing) {
}
