package io.github.qa.foundry.domain.design;

/**
 * What the generation reports about a value instead of hiding it: in
 * required-only mode, an object that requires no field gives {@code {}}
 * ({@code NoRequiredField}, E1.16).
 */
public record ValueNote(ValuePath path, String reason) {
   static final String NO_REQUIRED_FIELD = "NoRequiredField";
}
