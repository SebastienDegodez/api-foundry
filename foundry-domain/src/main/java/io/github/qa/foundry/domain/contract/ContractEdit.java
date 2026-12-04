package io.github.qa.foundry.domain.contract;

/**
 * What one correction changes in a contract (E1.15): after an audit, it names
 * the place the audit saw, a line; to the traffic, the operation and the field
 * the traffic shows (E2.10, E2.13); never a text offset. The
 * {@code ContractEditor} gateway finds it in the original text and changes
 * nothing else.
 */
public sealed interface ContractEdit permits ReferenceReplacement, ResponseAddition, EnumExtension, RequiredRelease,
      StatusDeclaration, OperationAddition, LinkAddition {
}
