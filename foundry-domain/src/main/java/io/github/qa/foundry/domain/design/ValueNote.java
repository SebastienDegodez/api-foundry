package io.github.qa.foundry.domain.design;

/**
 * What the generation reports about a value instead of hiding it: in
 * required-only mode, an object that requires no field gives {@code {}}
 * ({@code NoRequiredField}, E1.16); a scenario row value the contract rejects
 * ({@code OutsideContract}, E1.3); a value the sender masked that no rank of
 * PRD §9 resolves ({@code MaskedValueToComplete}, E2.15); an observed text that
 * holds {@code {{}, kept as observed although Microcks reads it as a template
 * ({@code ObservedTemplate}, E2.14).
 */
public record ValueNote(ValuePath path, String reason) {
   static final String NO_REQUIRED_FIELD = "NoRequiredField";
   static final String OUTSIDE_CONTRACT = "OutsideContract";
   static final String MASKED_VALUE_TO_COMPLETE = "MaskedValueToComplete";
   static final String OBSERVED_TEMPLATE = "ObservedTemplate";
}
