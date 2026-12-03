package io.github.qa.foundry.domain.contract;

/**
 * What one correction changes in a contract (E1.15): it names the place the
 * audit saw, a line, never a text offset; the {@code ContractEditor} gateway
 * finds it in the original text and changes nothing else.
 */
public sealed interface ContractEdit permits ReferenceReplacement, ResponseAddition {
   /** The line of the contract where the edit applies, from 1. */
   Line line();
}
